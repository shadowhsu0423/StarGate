using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G028
{
    public struct MergedQuad : IEquatable<MergedQuad>
    {
        public readonly int U;
        public readonly int V;
        public readonly int Width;
        public readonly int Height;
        public readonly int MaterialId;

        public int Area { get { return Width * Height; } }

        public MergedQuad(int u, int v, int width, int height, int materialId)
        {
            U = u; V = v; Width = width; Height = height; MaterialId = materialId;
        }

        public bool Equals(MergedQuad other)
        {
            return U == other.U && V == other.V && Width == other.Width
                && Height == other.Height && MaterialId == other.MaterialId;
        }
    }

    public sealed class FaceMergeOptions
    {
        public const int DefaultChunkSize = 32;
        public const int HardMaxDimension = 4096;

        public int MaxDimension { get; private set; }
        public int EmptyMaterialId { get; private set; }
        public static FaceMergeOptions Default { get { return new FaceMergeOptions(DefaultChunkSize, 0); } }

        public FaceMergeOptions(int maxDimension, int emptyMaterialId)
        {
            MaxDimension = maxDimension; EmptyMaterialId = emptyMaterialId;
        }
    }

    public static class FaceMerger
    {
        public static bool TryMergeSlice(int width, int height, int[] materials, FaceMergeOptions options, List<MergedQuad> output, out string error)
        {
            if (output == null) { error = "Output list is null."; return false; }
            if (options == null) { error = "Options is null."; return false; }
            if (options.MaxDimension <= 0 || options.MaxDimension > FaceMergeOptions.HardMaxDimension)
            { error = "MaxDimension out of range."; return false; }
            if (width <= 0 || height <= 0 || width > options.MaxDimension || height > options.MaxDimension)
            { error = "Slice dimensions out of range."; return false; }
            if (materials == null) { error = "Materials array is null."; return false; }
            long expected = (long)width * (long)height;
            if (expected != (long)materials.Length) { error = "Materials length mismatch."; return false; }

            bool[] visited = new bool[materials.Length];
            List<MergedQuad> staged = new List<MergedQuad>();
            for (int v = 0; v < height; v++)
            {
                int rowOffset = v * width;
                for (int u = 0; u < width; u++)
                {
                    int idx = rowOffset + u;
                    int mat = materials[idx];
                    if (visited[idx] || mat == options.EmptyMaterialId) { continue; }
                    int qw = 1;
                    while (u + qw < width && !visited[idx + qw] && materials[idx + qw] == mat) { qw++; }
                    int qh = 1;
                    bool expand = true;
                    while (v + qh < height && expand)
                    {
                        int nextRow = (v + qh) * width + u;
                        for (int dx = 0; dx < qw; dx++)
                        {
                            if (visited[nextRow + dx] || materials[nextRow + dx] != mat) { expand = false; break; }
                        }
                        if (expand) { qh++; }
                    }
                    for (int dy = 0; dy < qh; dy++)
                    {
                        int markRow = (v + dy) * width + u;
                        for (int dx = 0; dx < qw; dx++) { visited[markRow + dx] = true; }
                    }
                    staged.Add(new MergedQuad(u, v, qw, qh, mat));
                }
            }
            output.Clear();
            output.AddRange(staged);
            error = string.Empty;
            return true;
        }
    }
}
