namespace MouJig.Desktop;

partial class MainForm
{
    private Label developmentStatusLabel;

    private void InitializeComponent()
    {
        developmentStatusLabel = new Label();
        SuspendLayout();

        developmentStatusLabel.Dock = DockStyle.Fill;
        developmentStatusLabel.Name = "developmentStatusLabel";
        developmentStatusLabel.Text = "MJ-H00 | Project Bootstrap\r\nMouse Jiggler and Keep Awake engines are pending implementation.";
        developmentStatusLabel.TextAlign = ContentAlignment.MiddleCenter;

        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(464, 144);
        Controls.Add(developmentStatusLabel);
        MinimumSize = new Size(360, 148);
        Name = "MainForm";
        Padding = new Padding(16);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "MouJig";

        ResumeLayout(false);
    }
}
