namespace MouJig.Desktop;

internal sealed class ReadOnlyOption
{
    private readonly Control _editor;
    private readonly TextBox _value;
    public TableLayoutPanel Slot { get; }

    // Keep the native editor and its identifier. Show an accessible, copyable value in the same slot when locked.
    public ReadOnlyOption(Control editor, TableLayoutPanel layout)
    {
        _editor = editor;
        _value = new TextBox
        {
            Name = editor.Name + "Value",
            AccessibleName = editor.AccessibleName,
            AccessibleDescription = "Read only",
            ReadOnly = true,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Visible = false
        };
        TableLayoutPanelCellPosition position = layout.GetCellPosition(editor);
        Slot = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            Margin = editor.Margin,
            TabIndex = editor.TabIndex,
            TabStop = false
        };
        Slot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.Controls.Remove(editor);
        editor.Margin = Padding.Empty;
        editor.TabIndex = 0;
        _value.TabIndex = 1;
        Slot.Controls.Add(editor, 0, 0);
        Slot.Controls.Add(_value, 0, 1);
        layout.Controls.Add(Slot, position.Column, position.Row);
    }

    public void Render(bool editable, string text)
    {
        _editor.Enabled = editable;
        _editor.Visible = editable;
        _value.Text = text;
        _value.Visible = !editable;
    }

    public void ApplyTheme(DesktopTheme theme)
    {
        _value.BackColor = theme.ReadOnlySurface;
        _value.ForeColor = theme.Text;
    }
}
