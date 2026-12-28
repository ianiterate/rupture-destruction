namespace Unity.Jobs;

public interface IJob { void Execute(); }

public interface IJobParallelFor { void Execute(int index); }

public struct JobHandle
{
    internal System.Threading.Tasks.Task task;
    public readonly bool IsCompleted => task == null || task.IsCompleted;
    public readonly void Complete() => task?.GetAwaiter().GetResult();
    public static void ScheduleBatchedJobs() { }
}
