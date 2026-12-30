namespace FamilyBuilder.Models;

public record LayoutNode(PersonNode Person, double X, double Y, int Generation);

public record LayoutLine(double X1, double Y1, double X2, double Y2, string Kind);

public class TreeLayoutResult
{
    public List<LayoutNode> Nodes { get; set; } = new();
    public List<LayoutLine> Lines { get; set; } = new();
    public double Width { get; set; } = 900;
    public double Height { get; set; } = 600;
    public double CardWidth { get; set; } = 256;
    public double CardHeight { get; set; } = 92;
}
