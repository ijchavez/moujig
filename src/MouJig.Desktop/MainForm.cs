namespace MouJig.Desktop;

public partial class MainForm : Form
{
    public MainForm()
    {
        InitializeComponent();
        string version = System.Windows.Forms.Application.ProductVersion.Split('+', 2)[0];
        Text = $"{Text} {version}";
    }
}
