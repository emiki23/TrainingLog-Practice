using System.Reflection;
using TrainingLog.Models;

namespace TrainingLog.Forms;

internal static class GridSetup
{
    internal static void Configure<T>(DataGridView grid)
    {
        grid.AutoGenerateColumns = false;
        grid.Columns.Clear();
        foreach (PropertyInfo property in typeof(T).GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            var title = property.GetCustomAttribute<ColumnTitleAttribute>();
            var width = property.GetCustomAttribute<ColumnWidthAttribute>();
            var visible = property.GetCustomAttribute<ColumnVisibleAttribute>();
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = property.Name,
                DataPropertyName = property.Name,
                HeaderText = title?.Value ?? property.Name,
                Width = width?.Value ?? 120,
                Visible = visible?.Value ?? true
            });
        }
    }
}
