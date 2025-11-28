public enum NodeStatus
{
    Running,
    Success,
    Failure
}

public abstract class Node
{
    public abstract NodeStatus Execute();
}