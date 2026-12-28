using System;
using System.Threading.Tasks;

namespace Unity.Jobs;

public static class JobRunning
{
    public static void Run<T>(this T job)
        where T : struct, IJob => job.Execute();

    public static JobHandle Schedule<T>(this T job, JobHandle after = default)
        where T : struct, IJob
    {
        return new() { task = Task.Run(Execute) };

        void Execute() { after.Complete(); job.Execute(); }
    }

    // (Each thread with a copy of its own, as Unity does it.)
    public static JobHandle Schedule<T>(this T job, int count, int batch, JobHandle after = default)
        where T : struct, IJobParallelFor
    {
        after.Complete();
        if (count <= batch) Execute(0, count);
        else Parallel.For(0, (count + batch - 1) / batch, b => Execute(b * batch, Math.Min(count, (b + 1) * batch)));
        return default;

        void Execute(int from, int to)
        {
            var own = job;
            for (int i = from; i < to; i++) own.Execute(i);
        }
    }
}
