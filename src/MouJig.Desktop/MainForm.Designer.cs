using System.Windows.Forms.Automation;

namespace MouJig.Desktop;

partial class MainForm
{
    private const int Unit = DesktopTheme.Grid;
    private System.ComponentModel.IContainer components;
    private System.Windows.Forms.Timer refreshTimer;
    private Panel viewport;
    private TableLayoutPanel content;
    private TableLayoutPanel identity;
    private Panel logo;
    private TableLayoutPanel brand;
    private Label productName;
    private Label tagline;
    private TableLayoutPanel statusPanel;
    private Panel statusIcon;
    private Label SessionStatusLabel;
    private Label ElapsedTimeLabel;
    private Label modeLabel;
    private ComboBox ModeSelector;
    private Label modeDescription;
    private TableLayoutPanel modeOptions;
    private TableLayoutPanel mouseOptions;
    private Label intervalLabel;
    private Label displacementLabel;
    private ComboBox IntervalSelector;
    private ComboBox DisplacementSelector;
    private Label movementHelp;
    private CheckBox KeepDisplayOnCheckBox;
    private Label durationLabel;
    private ComboBox DurationSelector;
    private Button SessionActionButton;
    private Button SettingsButton;
    private Button AboutButton;
    private Label PreferencesStatusLabel;
    private TableLayoutPanel errorPanel;
    private Label SessionErrorLabel;
    private LinkLabel errorDetails;
    private TableLayoutPanel sessionActions;
    private TableLayoutPanel footer;
    private Label versionLabel;
    private LinkLabel repositoryLink;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components.Dispose();
            _hotkeyWindow?.Dispose();
            _actionImage?.Dispose();
            productName.Font.Dispose();
            SessionStatusLabel.Font.Dispose();
            SessionActionButton.Font.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        refreshTimer = new System.Windows.Forms.Timer(components);
        refreshTimer.Interval = 250;
        SuspendLayout();
        viewport = new Panel();
        viewport.Name = "viewport";
        viewport.AutoScroll = true;
        viewport.Dock = DockStyle.Fill;
        viewport.TabIndex = 0;
        viewport.TabStop = false;
        content = new TableLayoutPanel();
        content.Name = "content";
        content.AutoSize = true;
        content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        content.ColumnCount = 1;
        content.Margin = Padding.Empty;
        content.TabStop = false;
        content.Dock = DockStyle.Top;
        content.TabIndex = 0;
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        identity = new TableLayoutPanel();
        identity.Name = "identity";
        identity.AutoSize = true;
        identity.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        identity.ColumnCount = 2;
        identity.Margin = new Padding(0, 0, 0, 3 * Unit);
        identity.TabStop = false;
        identity.Dock = DockStyle.Fill;
        identity.TabIndex = 0;
        identity.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        identity.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        logo = new Panel();
        logo.Name = "logo";
        logo.Anchor = AnchorStyles.Left;
        logo.Margin = new Padding(0, 0, 2 * Unit, 0);
        logo.Size = new Size(12 * Unit, 12 * Unit);
        logo.TabStop = false;
        brand = new TableLayoutPanel();
        brand.Name = "brand";
        brand.AutoSize = true;
        brand.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        brand.ColumnCount = 1;
        brand.Margin = Padding.Empty;
        brand.TabStop = false;
        brand.Anchor = AnchorStyles.Left;
        productName = new Label();
        productName.Name = "productName";
        productName.AutoSize = true;
        productName.Text = "MouJig";
        productName.Margin = Padding.Empty;
        productName.Font = new Font(DesktopTheme.Typeface, 18F, FontStyle.Bold);
        tagline = new Label();
        tagline.Name = "tagline";
        tagline.AutoSize = true;
        tagline.Text = "Move less. Stay awake.";
        tagline.Margin = Padding.Empty;
        brand.Controls.Add(productName, 0, 0);
        brand.Controls.Add(tagline, 0, 1);
        identity.Controls.Add(logo, 0, 0);
        identity.Controls.Add(brand, 1, 0);
        statusPanel = new TableLayoutPanel();
        statusPanel.Name = "statusPanel";
        statusPanel.AutoSize = true;
        statusPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        statusPanel.ColumnCount = 3;
        statusPanel.Margin = new Padding(0, 0, 0, 3 * Unit);
        statusPanel.TabStop = false;
        statusPanel.Dock = DockStyle.Fill;
        statusPanel.Padding = new Padding(3 * Unit);
        statusPanel.MinimumSize = new Size(0, 13 * Unit);
        statusPanel.TabIndex = 1;
        statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        statusIcon = new Panel();
        statusIcon.Name = "statusIcon";
        statusIcon.Anchor = AnchorStyles.Left;
        statusIcon.Margin = new Padding(0, 0, 2 * Unit, 0);
        statusIcon.Size = new Size(6 * Unit, 6 * Unit);
        statusIcon.TabStop = false;
        SessionStatusLabel = new Label();
        SessionStatusLabel.Name = "SessionStatusLabel";
        SessionStatusLabel.AutoSize = true;
        SessionStatusLabel.Text = "Stopped";
        SessionStatusLabel.Margin = Padding.Empty;
        SessionStatusLabel.AccessibleName = "Session status: Stopped";
        SessionStatusLabel.LiveSetting = AutomationLiveSetting.Polite;
        SessionStatusLabel.Anchor = AnchorStyles.Left;
        SessionStatusLabel.Font = new Font(DesktopTheme.Typeface, 14F, FontStyle.Bold);
        ElapsedTimeLabel = new Label();
        ElapsedTimeLabel.Name = "ElapsedTimeLabel";
        ElapsedTimeLabel.AutoSize = true;
        ElapsedTimeLabel.Text = "";
        ElapsedTimeLabel.Margin = Padding.Empty;
        ElapsedTimeLabel.AccessibleName = "Elapsed time";
        ElapsedTimeLabel.Anchor = AnchorStyles.Right;
        ElapsedTimeLabel.Visible = false;
        statusPanel.Controls.Add(statusIcon, 0, 0);
        statusPanel.Controls.Add(SessionStatusLabel, 1, 0);
        statusPanel.Controls.Add(ElapsedTimeLabel, 2, 0);
        modeLabel = new Label();
        modeLabel.Name = "modeLabel";
        modeLabel.AutoSize = true;
        modeLabel.Text = "&Mode";
        modeLabel.Margin = Padding.Empty;
        modeLabel.TabIndex = 2;
        ModeSelector = new ComboBox();
        ModeSelector.Name = "ModeSelector";
        ModeSelector.AccessibleName = "Mode";
        ModeSelector.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        ModeSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        ModeSelector.FormattingEnabled = true;
        ModeSelector.Margin = new Padding(0, Unit, 0, 0);
        ModeSelector.TabIndex = 3;
        ModeSelector.Margin = new Padding(0, Unit, 0, 2 * Unit);
        modeDescription = new Label();
        modeDescription.Name = "modeDescription";
        modeDescription.AutoSize = true;
        modeDescription.Text = "Small cursor movements during eligible idle intervals.";
        modeDescription.Margin = new Padding(0, 0, 0, 2 * Unit);
        modeDescription.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        modeDescription.MinimumSize = new Size(0, 6 * Unit);
        modeOptions = new TableLayoutPanel();
        modeOptions.Name = "modeOptions";
        modeOptions.AutoSize = true;
        modeOptions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        modeOptions.ColumnCount = 1;
        modeOptions.Margin = new Padding(0, 0, 0, 2 * Unit);
        modeOptions.TabStop = false;
        modeOptions.Dock = DockStyle.Fill;
        modeOptions.TabIndex = 4;
        modeOptions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        mouseOptions = new TableLayoutPanel();
        mouseOptions.Name = "mouseOptions";
        mouseOptions.AutoSize = true;
        mouseOptions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        mouseOptions.ColumnCount = 2;
        mouseOptions.Margin = Padding.Empty;
        mouseOptions.TabStop = false;
        mouseOptions.Dock = DockStyle.Fill;
        mouseOptions.TabIndex = 0;
        mouseOptions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        mouseOptions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        intervalLabel = new Label();
        intervalLabel.Name = "intervalLabel";
        intervalLabel.AutoSize = true;
        intervalLabel.Text = "&Interval";
        intervalLabel.Margin = Padding.Empty;
        intervalLabel.TabIndex = 0;
        displacementLabel = new Label();
        displacementLabel.Name = "displacementLabel";
        displacementLabel.AutoSize = true;
        displacementLabel.Text = "Nominal mo&vement";
        displacementLabel.Margin = new Padding(Unit, 0, 0, 0);
        displacementLabel.TabIndex = 2;
        IntervalSelector = new ComboBox();
        IntervalSelector.Name = "IntervalSelector";
        IntervalSelector.AccessibleName = "Interval";
        IntervalSelector.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        IntervalSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        IntervalSelector.FormattingEnabled = true;
        IntervalSelector.Margin = new Padding(0, Unit, 0, 0);
        IntervalSelector.TabIndex = 1;
        IntervalSelector.Margin = new Padding(0, Unit, Unit, 0);
        DisplacementSelector = new ComboBox();
        DisplacementSelector.Name = "DisplacementSelector";
        DisplacementSelector.AccessibleName = "Nominal movement";
        DisplacementSelector.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        DisplacementSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        DisplacementSelector.FormattingEnabled = true;
        DisplacementSelector.Margin = new Padding(0, Unit, 0, 0);
        DisplacementSelector.TabIndex = 3;
        DisplacementSelector.Margin = new Padding(Unit, Unit, 0, 0);
        movementHelp = new Label();
        movementHelp.Name = "movementHelp";
        movementHelp.AutoSize = true;
        movementHelp.Text = "Actual movement can vary in Windows.";
        movementHelp.Margin = new Padding(0, 2 * Unit, 0, 0);
        movementHelp.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        mouseOptions.Controls.Add(intervalLabel, 0, 0);
        mouseOptions.Controls.Add(IntervalSelector, 0, 1);
        mouseOptions.Controls.Add(displacementLabel, 1, 0);
        mouseOptions.Controls.Add(DisplacementSelector, 1, 1);
        mouseOptions.Controls.Add(movementHelp, 0, 2);
        mouseOptions.SetColumnSpan(movementHelp, 2);
        KeepDisplayOnCheckBox = new CheckBox();
        KeepDisplayOnCheckBox.Name = "KeepDisplayOnCheckBox";
        KeepDisplayOnCheckBox.AccessibleName = "Keep display on";
        KeepDisplayOnCheckBox.AutoSize = true;
        KeepDisplayOnCheckBox.Margin = new Padding(0, Unit, 0, 0);
        KeepDisplayOnCheckBox.TabIndex = 1;
        KeepDisplayOnCheckBox.Text = "Keep &display on";
        KeepDisplayOnCheckBox.UseVisualStyleBackColor = true;
        KeepDisplayOnCheckBox.Visible = false;
        modeOptions.Controls.Add(mouseOptions, 0, 0);
        modeOptions.Controls.Add(KeepDisplayOnCheckBox, 0, 1);
        durationLabel = new Label();
        durationLabel.Name = "durationLabel";
        durationLabel.AutoSize = true;
        durationLabel.Text = "Ma&ximum duration";
        durationLabel.Margin = Padding.Empty;
        durationLabel.TabIndex = 5;
        DurationSelector = new ComboBox();
        DurationSelector.Name = "DurationSelector";
        DurationSelector.AccessibleName = "Maximum duration";
        DurationSelector.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        DurationSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        DurationSelector.FormattingEnabled = true;
        DurationSelector.Margin = new Padding(0, Unit, 0, 0);
        DurationSelector.TabIndex = 6;
        DurationSelector.Margin = new Padding(0, Unit, 0, 3 * Unit);
        SessionActionButton = new Button();
        SessionActionButton.Name = "SessionActionButton";
        SessionActionButton.AccessibleName = "Start session";
        SessionActionButton.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        SessionActionButton.AutoSize = true;
        SessionActionButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        SessionActionButton.Font = new Font(DesktopTheme.Typeface, 10F, FontStyle.Bold);
        SessionActionButton.Margin = Padding.Empty;
        SessionActionButton.MinimumSize = new Size(0, 10 * Unit);
        SessionActionButton.Padding = new Padding(2 * Unit, Unit, 2 * Unit, Unit);
        SessionActionButton.TabIndex = 7;
        SessionActionButton.Text = "Start session";
        SessionActionButton.TextImageRelation = TextImageRelation.ImageBeforeText;
        SessionActionButton.UseVisualStyleBackColor = true;
        errorPanel = new TableLayoutPanel();
        errorPanel.Name = "errorPanel";
        errorPanel.AutoSize = true;
        errorPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        errorPanel.ColumnCount = 1;
        errorPanel.Margin = new Padding(0, 2 * Unit, 0, 0);
        errorPanel.TabStop = false;
        errorPanel.Dock = DockStyle.Fill;
        errorPanel.TabIndex = 8;
        errorPanel.Visible = false;
        errorPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        SessionErrorLabel = new Label();
        SessionErrorLabel.Name = "SessionErrorLabel";
        SessionErrorLabel.AutoSize = true;
        SessionErrorLabel.Text = "";
        SessionErrorLabel.Margin = Padding.Empty;
        SessionErrorLabel.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        SessionErrorLabel.LiveSetting = AutomationLiveSetting.Assertive;
        errorDetails = new LinkLabel();
        errorDetails.Name = "errorDetails";
        errorDetails.AccessibleName = "Session error details";
        errorDetails.AutoSize = true;
        errorDetails.Margin = new Padding(0, Unit, 0, 0);
        errorDetails.TabIndex = 0;
        errorDetails.TabStop = true;
        errorDetails.Text = "Error details";
        errorPanel.Controls.Add(SessionErrorLabel, 0, 0);
        errorPanel.Controls.Add(errorDetails, 0, 1);
        PreferencesStatusLabel = new Label
        {
            Name = "PreferencesStatusLabel",
            AccessibleName = "Preferences status",
            LiveSetting = AutomationLiveSetting.Polite,
            AutoSize = true,
            MaximumSize = new Size(320, 0),
            Visible = false
        };
        SettingsButton = new Button
        {
            Name = "SettingsButton",
            AccessibleName = "Settings",
            Text = "&Settings",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            MinimumSize = new Size(0, 7 * Unit),
            TabIndex = 0
        };
        AboutButton = new Button
        {
            Name = "AboutButton",
            AccessibleName = "About MouJig",
            Text = "&About",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            MinimumSize = new Size(0, 7 * Unit),
            TabIndex = 1
        };
        footer = new TableLayoutPanel();
        footer.Name = "footer";
        footer.AutoSize = true;
        footer.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        footer.ColumnCount = 4;
        footer.Margin = new Padding(0, 2 * Unit, 0, 0);
        footer.TabStop = false;
        footer.Dock = DockStyle.Fill;
        footer.TabIndex = 2;
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        versionLabel = new Label();
        versionLabel.Name = "versionLabel";
        versionLabel.AutoSize = true;
        versionLabel.Text = "v0.1.0 · MIT";
        versionLabel.Margin = Padding.Empty;
        versionLabel.Anchor = AnchorStyles.Right;
        repositoryLink = new LinkLabel();
        repositoryLink.Name = "repositoryLink";
        repositoryLink.AccessibleName = "Open MouJig repository in browser";
        repositoryLink.Anchor = AnchorStyles.Left;
        repositoryLink.AutoSize = true;
        repositoryLink.MinimumSize = new Size(0, 7 * Unit);
        repositoryLink.TextAlign = ContentAlignment.MiddleLeft;
        repositoryLink.Margin = new Padding(2 * Unit, 0, 0, 0);
        repositoryLink.TabIndex = 2;
        repositoryLink.TabStop = true;
        repositoryLink.Text = "&Repository";
        footer.Controls.Add(SettingsButton, 0, 0);
        footer.Controls.Add(AboutButton, 1, 0);
        footer.Controls.Add(repositoryLink, 2, 0);
        footer.Controls.Add(versionLabel, 3, 0);
        content.Controls.Add(identity, 0, 0);
        content.Controls.Add(statusPanel, 0, 1);
        content.Controls.Add(modeLabel, 0, 2);
        content.Controls.Add(ModeSelector, 0, 3);
        content.Controls.Add(modeDescription, 0, 4);
        content.Controls.Add(modeOptions, 0, 5);
        content.Controls.Add(durationLabel, 0, 6);
        content.Controls.Add(DurationSelector, 0, 7);
        content.Controls.Add(errorPanel, 0, 8);
        content.Controls.Add(PreferencesStatusLabel, 0, 9);
        viewport.Controls.Add(content);
        sessionActions = new TableLayoutPanel();
        sessionActions.Name = "sessionActions";
        sessionActions.AutoSize = true;
        sessionActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        sessionActions.ColumnCount = 1;
        sessionActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        sessionActions.Dock = DockStyle.Bottom;
        sessionActions.Padding = new Padding(0, 2 * Unit, 0, 0);
        sessionActions.TabIndex = 1;
        sessionActions.TabStop = false;
        sessionActions.Controls.Add(SessionActionButton, 0, 0);
        sessionActions.Controls.Add(footer, 0, 1);
        SessionActionButton.TabIndex = 0;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(380, 476);
        MinimumSize = new Size(344, 320);
        Name = "MainForm";
        AccessibleName = "MouJig";
        Padding = new Padding(4 * Unit);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "MouJig";
        Controls.Add(viewport);
        Controls.Add(sessionActions);
        refreshTimer.Tick += RefreshTimer_Tick;
        logo.Paint += Logo_Paint;
        statusIcon.Paint += StatusIcon_Paint;
        ModeSelector.SelectedIndexChanged += ModeSelector_SelectedIndexChanged;
        SessionActionButton.Click += SessionActionButton_Click;
        SettingsButton.Click += SettingsButton_Click;
        AboutButton.Click += AboutButton_Click;
        errorDetails.LinkClicked += ErrorDetails_LinkClicked;
        repositoryLink.LinkClicked += RepositoryLink_LinkClicked;
        FormClosing += MainForm_FormClosing;
        ResumeLayout(false);
    }
}
