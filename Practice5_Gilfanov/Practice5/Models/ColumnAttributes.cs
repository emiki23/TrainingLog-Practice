namespace TrainingLog.Models;

[AttributeUsage(AttributeTargets.Property)]
public sealed class ColumnTitleAttribute(string value) : Attribute
{
    public string Value { get; } = value;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class ColumnWidthAttribute(int value) : Attribute
{
    public int Value { get; } = value;
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class ColumnVisibleAttribute(bool value) : Attribute
{
    public bool Value { get; } = value;
}
