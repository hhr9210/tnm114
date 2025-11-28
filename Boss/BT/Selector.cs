using System.Collections.Generic;

public class Selector : Node
{
    private List<Node> children;

    public Selector(List<Node> children)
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
                    return NodeStatus.Success;
                case NodeStatus.Running:
                    return NodeStatus.Running;
                case NodeStatus.Failure:
                    continue;
            }
        }
        return NodeStatus.Failure;
    }
}