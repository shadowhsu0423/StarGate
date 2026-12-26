using System;
using System.Collections.Generic;

namespace StarGate.Business.Forge
{
    public sealed class Deposit
    {
        public readonly Item Ore;
        public readonly int Yield;
        public readonly string Material;
        public bool Empty { get; private set; }

        public Deposit(uint seed, uint node, Item ore, int min, int max, string material)
        {
            if (ore == null || min < 1 || max < min || !Catalog.Valid(material))
                throw new ArgumentException("Invalid deposit");
            Ore = ore;
            Material = material;
            unchecked
            {
                uint x = seed + (node + 1u) * 0x9E3779B9u;
                x = (x ^ (x >> 16)) * 0x7feb352du;
                x = (x ^ (x >> 15)) * 0x846ca68bu;
                x ^= x >> 16;
                Yield = min + (int)(((ulong)x * (uint)(max-min+1)) >> 32);
            }
        }

        public bool Collect(Bag bag)
        {
            if (Empty || bag == null || !bag.Add(Ore,Yield)) return false;
            Empty = true;
            return true;
        }
    }
}
