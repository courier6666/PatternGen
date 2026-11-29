using System.IO;

namespace PatternGen.SampleApp;

public static class CompositeDemos
{
    public static void RunGraphics(TextWriter output)
    {
        var inner = new CompoundGraphic();
        inner.Add(new Dot(2, 2, output));
        inner.Add(new Dot(3, 3, output));

        var picture = new CompoundGraphic();
        picture.Add(new Dot(1, 1, output));
        picture.Add(inner);
        picture.Draw();
    }

    public static void RunMenu(TextWriter output)
    {
        var help = new SubMenu();
        help.Add(new MenuLink("Docs", "/docs", output));
        help.Add(new MenuLink("About", "/about", output));

        var main = new SubMenu();
        main.Add(new MenuLink("Home", "/", output));
        main.Add(help);
        main.Render();
    }

    public static void RunOrgChart(TextWriter output)
    {
        var engineering = new Department();
        engineering.Add(new Employee("Dana", "Engineer", output));
        engineering.Add(new Employee("Eli", "Engineer", output));

        var company = new Department();
        company.Add(new Employee("Ann", "CEO", output));
        company.Add(engineering);
        company.ShowStructure();
        output.WriteLine($"company has {company.DirectUnits} direct units");
    }

    public static void RunBillOfMaterials(TextWriter output)
    {
        var bracket = new MachineAssembly();
        bracket.Add(new Screw("M4", 0.10m, 8, output));
        bracket.Add(new Screw("M6", 0.25m, 4, output));

        var machine = new MachineAssembly();
        machine.Add(bracket);
        machine.Add(new Screw("M8", 0.40m, 2, output));
        machine.PrintCost();
        output.WriteLine($"machine has {machine.PartCount} top-level parts");
    }

    public static void RunTaskList(TextWriter output)
    {
        // The model omits options, so the generated operation uses the default name Operation().
        var release = new TaskGroup();
        release.Add(new SimpleTask("write changelog", output));
        release.Add(new SimpleTask("tag version", output));

        var sprint = new TaskGroup();
        sprint.Add(new SimpleTask("fix bug #12", output));
        sprint.Add(release);
        sprint.Operation();
    }

    public static void RunFileTree(TextWriter output)
    {
        // FileItem started as a scaffold; Folder.CountFiles uses the generated Children property.
        var src = new Folder();
        src.Add(new FileItem("a.cs", output));
        src.Add(new FileItem("b.cs", output));

        var root = new Folder();
        root.Add(new FileItem("readme.md", output));
        root.Add(src);
        root.PrintTree();
        output.WriteLine($"{root.CountFiles()} files");
    }
}
