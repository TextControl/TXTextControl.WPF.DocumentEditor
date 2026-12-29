using System.IO;
using TXTextControl;
using WpfInfrastructure;

namespace WpfDocumentEditor;
public partial class MainWindow : CampaignWindow
{
    public MainWindow()
    {
        InitializeComponent();
        Configure(new ViewModel { Title = "Engineering proposal · TX Text Control WPF" }, "DocumentEditor");
        Register("Reset", ResetProposal);
        Register("New", NewDocument);
        Register("Delivery", () =>
        {
            Go("Delivery milestones");
            Ribbon.SelectedItem = WorkflowTab;
        });
        Register("ShowOutputs", ShowWorkflow);
        StartWorkflow();
    }

    public static byte[] Proposal() => DocumentFactory.Build("Warehouse integration proposal", [DocumentFactory.P("Warehouse integration proposal", "Title"), DocumentFactory.P("Prepared for Meridian Logistics · January 2027"), DocumentFactory.P("Engineering brief", "Heading1"), DocumentFactory.P("Meridian Logistics is connecting its warehouse dashboards to a new service platform. Cedar Engineering will prepare the interface specification, implement the integration, and deliver an editable operations guide."), DocumentFactory.P("Delivery approach", "Heading1"), DocumentFactory.P("The desktop team reviews specifications in a WPF application. Operators can adjust tables, add technical illustrations, and export an approved PDF while retaining the source document for the next release."), DocumentFactory.Table(["Work package", "Days", "Estimate"], ["Interface mapping", "4", "$3,600.00"], ["Integration development", "9", "$8,100.00"], ["Verification and handover", "3", "$2,700.00"]), DocumentFactory.Break(), DocumentFactory.P("Delivery milestones", "Heading1"), DocumentFactory.P("The project begins with a workshop on warehouse events and document requirements. The first integration is reviewed with the operations team before the final handover."), DocumentFactory.Table(["Milestone", "Target"], ["Interface specification", "January 12"], ["Pilot integration", "January 26"], ["Operations handover", "February 2"]), DocumentFactory.P("Responsibilities", "Heading1"), DocumentFactory.P("Meridian nominates one operations contact. Cedar Engineering maintains the editable guide and records each approved delivery as a separate PDF.")], true);
    protected override Task InitializeDocument()
    {
        ResetProposal();
        return Task.CompletedTask;
    }

    private void ResetProposal()
    {
        if (!CanDiscard())
            return;
        LoadDocument(File.Exists(Asset("engineering-proposal.docx")) ? File.ReadAllBytes(Asset("engineering-proposal.docx")) : Proposal());
        CurrentPath = null;
        Go("Warehouse integration proposal");
        Editor.ScrollLocation = new System.Windows.Point(0, 0);
        State.Status = "Engineering proposal loaded · ready to edit";
    }

    private void NewDocument()
    {
        if (!CanDiscard())
            return;
        Editor.Text = "";
        CurrentPath = null;
        State.Dirty = false;
        State.Status = "New document";
    }

    protected override void DocumentChanged() => State.Status = "Unsaved changes";
    private void ExportExample()
    {
        string file = Path.Combine(OutputFolder, "engineering-proposal.pdf");
        Editor.Save(file, StreamType.AdobePDF);
        VerifyPdf(file);
        AddOutput(file, "PDF exported");
        ShowWorkflow();
    }

    protected override List<Snapshot> ScreenshotScenarios() => [Shot("01-editor-overview", () =>
    {
        ResetProposal();
        Sidebar.IsShown = false;
        WorkflowSidebar.IsShown = false;
        Ribbon.SelectedIndex = 0;
    }), Shot("02-rich-formatting", () =>
    {
        Go("Engineering brief");
        Editor.ScrollLocation = new System.Windows.Point(0, 0);
        Sidebar.ContentLayout = TXTextControl.WPF.Sidebar.SidebarContentLayout.Styles;
        Sidebar.IsShown = true;
    }), Shot("03-document-layout", () =>
    {
        Sidebar.IsShown = false;
        Go("Delivery milestones");
        Ribbon.SelectedItem = WorkflowTab;
    }), Shot("04-pdf-export", () =>
    {
        ResetProposal();
        ExportExample();
    })];
    public override Task RunChecks()
    {
        ResetProposal();
        Check(Editor.Pages >= 2 && Editor.Tables.Count == 2 && Editor.Images.Count == 1, "Paginated document objects");
        Directory.CreateDirectory(Path.GetDirectoryName(Asset("engineering-proposal.docx"))!);
        File.WriteAllBytes(Asset("engineering-proposal.docx"), Docx());
        foreach (var extension in new[]
        {
            "docx",
            "rtf",
            "html",
            "tx"
        }

        )
        {
            var file = Path.Combine(OutputFolder, "engineering-proposal." + extension);
            SaveTo(file);
            OpenFile(file);
            Check(Editor.Text.Contains("Delivery milestones") && Editor.Tables.Count >= 1, extension + " round trip");
        }

        ResetProposal();
        Go("Engineering brief");
        Editor.Selection.Bold = true;
        Editor.Select(0, 0);
        Editor.Selection.Text = "Revised engineering proposal\n";
        Check(State.Dirty, "Changed event updates the view model");
        string edited = Path.Combine(OutputFolder, "edited.docx");
        SaveTo(edited);
        Check(!State.Dirty, "Saving clears dirty state");
        OpenFile(edited);
        Check(Editor.Text.Contains("Revised engineering proposal"), "Edited DOCX persisted");
        string before = Editor.Text;
        State.Dirty = true;
        Confirmation = (_, _) => false;
        NewDocument();
        OpenDocument();
        Check(Editor.Text == before, "Canceling discard leaves content intact");
        Confirmation = null;
        File.WriteAllText(Path.Combine(OutputFolder, "invalid.docx"), "invalid");
        bool rejected = false;
        try
        {
            OpenFile(Path.Combine(OutputFolder, "invalid.docx"));
        }
        catch (Exception)
        {
            rejected = true;
        }

        Check(rejected && Editor.Text == before, "Failed import preserves current document");
        ResetProposal();
        ExportExample();
        return Task.CompletedTask;
    }
}
