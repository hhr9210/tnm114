using System.Collections.Generic;

public class Sequence : Node
{
    private List<Node> children;

    public Sequence(List<Node> children)
    {
        this.children = children;
    }

    public override NodeStatus Execute()
    {
        foreach (var child in children)
        {
            switch (child.Execute())
            {
                case NodeStatus.Success:
                    continue;
                case NodeStatus.Running:
                    return NodeStatus.Running;
                case NodeStatus.Failure:
                    return NodeStatus.Failure;
            }
        }
        return NodeStatus.Success;
    }
}