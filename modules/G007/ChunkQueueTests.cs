using System;
using System.Collections.Generic;

namespace StarGate.Proposals.ChunkQueue
{
    internal static class ChunkQueueTests
    {
        private static void Assert(bool cond, string msg)
        {
            if (!cond) throw new InvalidOperationException("FAIL: " + msg);
        }

        public static int Main()
        {
            try
            {
                var cfg = new ChunkQueueConfig { MaxPerFrame = 1, MaxPending = 3, DistanceWeight = 1.0, WaitAgeWeight = 5.0, MaxDistanceClamp = 100.0 };
                var q = new ChunkRebuildQueue(cfg);
                var origin = new ChunkCoord(0, 0, 0);
                long r1, r2, rFar, rNear, rExtra;

                // 1. 多次編輯同塊：去重、revision 遞增、過期結果丟棄
                var c0 = new ChunkCoord(1, 0, 0);
                Assert(q.Enqueue(c0, out r1) && r1 == 1, "first enqueue");
                Assert(q.Enqueue(c0, out r2) && r2 == 2, "dedup enqueue");
                Assert(q.PendingCount == 1, "dedup count");
                Assert(!q.TryAcceptResult(c0, r1), "stale rev rejected");
                Assert(q.TryAcceptResult(c0, r2), "latest rev accepted");

                // 2. 距離極值與避免遠處飢餓
                var far = new ChunkCoord(int.MaxValue, int.MinValue, 0);
                Assert(q.Enqueue(far, out rFar), "extreme far enqueue");
                var near = new ChunkCoord(2, 0, 0);
                Assert(q.Enqueue(near, out rNear), "near enqueue");
                Assert(!q.Enqueue(new ChunkCoord(3, 0, 0), out rExtra) && rExtra == 0 && q.PendingCount == 3, "bounded capacity no partial commit");

                List<RebuildJob> f0 = q.DequeueFrame(origin);
                Assert(f0.Count == 1 && f0[0].Coord.Equals(c0) && f0[0].Revision == 2, "frame 0 picks nearest");
                for (int i = 0; i < 25; i++)
                {
                    long tmp;
                    q.Enqueue(new ChunkCoord(2, 0, i + 1), out tmp);
                    List<RebuildJob> batch = q.DequeueFrame(origin);
                    if (batch.Count == 1 && batch[0].Coord.Equals(far)) break;
                }
                Assert(!q.TryAcceptResult(far, rFar - 1) && q.TryAcceptResult(far, rFar), "far chunk served and rev valid");

                // 3. 取消卸載：移除佇列並使在途結果失效
                var cUnload = new ChunkCoord(4, 0, 0);
                long rUnload;
                Assert(q.Enqueue(cUnload, out rUnload), "enqueue unload target");
                Assert(q.CancelUnload(cUnload), "cancel unload");
                Assert(!q.TryAcceptResult(cUnload, rUnload), "unloaded result rejected");

                // 4. 非法設定拒絕
                bool threw = false;
                try { new ChunkRebuildQueue(new ChunkQueueConfig { MaxPerFrame = 0 }); }
                catch (ArgumentOutOfRangeException) { threw = true; }
                Assert(threw, "invalid config throws");

                Console.WriteLine("ChunkQueueTests: ALL PASSED");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        }
    }
}
