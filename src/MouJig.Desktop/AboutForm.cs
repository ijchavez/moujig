namespace MouJig.Desktop;

internal sealed class AboutForm : Form
{
    private readonly Font _titleFont = new(DesktopTheme.Typeface, 18F, FontStyle.Bold);

    public AboutForm()
    {
        SuspendLayout();
        Name = "AboutForm";
        AccessibleName = "About MouJig";
        Text = "About MouJig";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        Padding = new Padding(16);

        Panel logo = new() { Size = new Size(52, 52), Margin = new Padding(0), TabStop = false };
        Label title = new() { Text = "MouJig", AutoSize = true, Font = _titleFont, Margin = Padding.Empty };
        Label version = new() { Text = $"Version {ProductInformation.Version}", AutoSize = true };
        TableLayoutPanel brand = new() { AutoSize = true, ColumnCount = 2, TabStop = false, Margin = Padding.Empty };
        brand.Controls.Add(logo, 0, 0);
        brand.SetRowSpan(logo, 2);
        brand.Controls.Add(title, 1, 0);
        brand.Controls.Add(version, 1, 1);

        LinkLabel repository = new()
        {
            Name = "RepositoryLink",
            Text = "&View source code",
            AccessibleName = "View MouJig source code in browser",
            AutoSize = true,
            MinimumSize = new Size(0, 28),
            TextAlign = ContentAlignment.MiddleLeft,
            TabStop = true
        };
        repository.LinkClicked += (_, _) => ProductInformation.OpenRepository(this);

        TableLayoutPanel content = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, TabStop = false };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        content.Controls.Add(brand);
        content.Controls.Add(Paragraph("Move less. Stay awake."));
        content.Controls.Add(Paragraph("A lightweight mouse jiggler and keep-awake utility for Windows."));
        content.Controls.Add(Paragraph("C# · .NET 10 · Windows Forms"));
        content.Controls.Add(Paragraph("Copyright © 2026 Gerardo Chavez · MIT License"));
        content.Controls.Add(Paragraph("No ads. No telemetry. No accounts."));
        content.Controls.Add(repository);
        Panel viewport = new() { Dock = DockStyle.Fill, AutoScroll = true, TabStop = false };
        viewport.Controls.Add(content);

        Button close = new()
        {
            Name = "AboutCloseButton",
            Text = "Close",
            DialogResult = DialogResult.Cancel,
            Anchor = AnchorStyles.Right,
            MinimumSize = new Size(80, 30),
            AutoSize = true
        };
        TableLayoutPanel actions = new() { Dock = DockStyle.Bottom, AutoSize = true, TabIndex = 1, TabStop = false };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        actions.Controls.Add(close, 0, 0);
        Controls.Add(viewport);
        Controls.Add(actions);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(378, 326);
        MinimumSize = new Size(300, 230);
        CancelButton = close;
        AcceptButton = close;
        ActiveControl = close;
        DesktopTheme.AddButtonFocusIndicator(close);
        DesktopTheme theme = DesktopTheme.FromWindows();
        logo.Paint += (_, e) => DesktopGlyphs.DrawLogo(e.Graphics, logo.ClientSize, theme);
        DesktopTheme.ApplyToDialog(this, current =>
        {
            theme = current;
            current.StyleLink(repository);
            current.StyleButton(close);
            logo.Invalidate();
        });
        ResumeLayout(false);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _titleFont.Dispose();
        }
    }

    private static Label Paragraph(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Margin = new Padding(0, 4, 0, 3)
    };
}
