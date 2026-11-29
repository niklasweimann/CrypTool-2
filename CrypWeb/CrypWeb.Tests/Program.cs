// Command line checks for CrypWeb.
//
//   dotnet run --project CrypWeb.Tests -- <template folder> [command] [arguments]
//
// Without a command the self test runs (editor operations, settings, .cwm round trip, AES, a few templates).
//
//   runall              run every template and render every presentation (the main regression check, takes minutes)
//   roundtrip           read -> write -> compare every template
//   snapall             write every presentation to CrypWeb.App/wwwroot/_snap/ (overview: _snap/index.html)
//   snap <tpl> [args]   write the presentations of one template; args: Element.Property=value | size:id=WxH | event:id:kind:v:x:y
//   probe <tpl>         run one template and print the last value on every connector (CT2_TRACE=1 prints exceptions)
//   settings <tpl>      print the stored settings of a template's components
//   runtype <type>      run every template containing the component type, with timings
//   palette <out.json>  write the palette entries found in the templates
//   derive <base.cwm> <out.cwm> <edits.json>   copy a template and change component settings (tools/gen/derived_templates.py)
//   kdemo               key search data for the templates
//   fuzzy [query]       checks of the fuzzy search of the lists; with a query: the templates it finds, best first
//   kat                 known-answer tests of the components added for the function list (ComponentTests.cs)
//   functions [file]  coverage of the CrypTool function list (docs/reference/functions.json, made by tools/gen/functions.py)
//   culture | bindtest | triggertest | present3d     checks of single features
using CrypWeb.Tests;

var templateFolder = args.Length > 0 ? args[0] : "../Templates";
// template data files (pictures, examples) are read from the template folder
CrypTool.Web.Core.TemplateFiles.Root = Path.GetFullPath(templateFolder);

var command = args.Length > 1 ? args[1] : "";
switch (command)
{
    case "culture":
        DebugCommands.Culture(templateFolder, args);
        break;
    case "roundtrip":
        RoundTripCommand.Run(templateFolder, args);
        break;
    case "runall":
        await RunAllCommand.Run(templateFolder, args);
        break;
    case "bindtest":
        DebugCommands.BindTest(templateFolder, args);
        break;
    case "triggertest":
        DebugCommands.TriggerTest(templateFolder, args);
        break;
    case "present3d":
        await DebugCommands.Present3D(templateFolder, args);
        break;
    case "probe" when args.Length > 2:
        await DebugCommands.Probe(templateFolder, args);
        break;
    case "settings" when args.Length > 2:
        DebugCommands.Settings(templateFolder, args);
        break;
    case "snapall":
        await SnapCommands.SnapAll(templateFolder, args);
        break;
    case "snap" when args.Length > 2:
        await SnapCommands.Snap(templateFolder, args);
        break;
    case "runtype" when args.Length > 2:
        await DebugCommands.RunType(templateFolder, args);
        break;
    case "derive" when args.Length > 4:
        Environment.ExitCode = DeriveCommand.Run(args) ? 0 : 1;
        break;
    case "api" when args.Length > 2:   // lists the public constructors and methods of BouncyCastle types whose name contains args[2]
        foreach (var type in typeof(Org.BouncyCastle.Crypto.IDigest).Assembly.GetTypes().Where(t => t.IsPublic && t.Name.Contains(args[2], StringComparison.OrdinalIgnoreCase)))
        {
            Console.WriteLine(type.FullName);
            foreach (var f in type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)) Console.WriteLine("   field " + f.FieldType.Name + " " + f.Name);
            foreach (var c in type.GetConstructors()) Console.WriteLine("   new(" + string.Join(", ", c.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) + ")");
            foreach (var m in type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly).Where(m => !m.IsSpecialName))
                Console.WriteLine("   " + (m.IsStatic ? "static " : "") + m.ReturnType.Name + " " + m.Name + "(" + string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) + ")");
        }
        break;
    case "kdemo":   // key, plaintext and ciphertext of the key search templates (tools/gen/derived_templates.py)
        for (int cipher = 0; cipher < global::KeySearch.KeySearching.Names.Length; cipher++)
        {
            var key = Enumerable.Range(0, global::KeySearch.KeySearching.KeyLength(cipher)).Select(i => (byte)(0x3b * (i + 1) + cipher)).ToArray();
            var plaintext = global::KeySearch.KeySearching.FromHex("546865207365637265742069732073616665");   // "The secret is safe" (18 bytes) cut to whole blocks below
            int block = cipher == 2 ? 18 : (cipher == 0 || cipher == 6 || cipher == 8 || cipher == 1 || cipher == 9 || cipher == 10 || cipher == 12) ? 8 : 16;
            plaintext = plaintext.Take(block).ToArray();
            Console.WriteLine(cipher + "|" + global::KeySearch.KeySearching.ToHex(key) + "|" + global::KeySearch.KeySearching.ToHex(plaintext) + "|" + global::KeySearch.KeySearching.ToHex(global::KeySearch.KeySearching.Encrypt(cipher, key, plaintext)));
        }
        break;
    case "adem":    // example data of the analysis templates (tools/gen/derived_templates.py)
        Console.WriteLine("hill|" + global::ClassicAnalysis.ClassicAnalyses.HillEncrypt("HELLOWORLDFROMTHEHILLCIPHERXYZ", new int[,] { { 6, 24, 1 }, { 13, 16, 10 }, { 20, 17, 15 } }));
        Console.WriteLine("fleissner|" + global::ClassicAnalysis.ClassicAnalyses.FleissnerEncrypt("THEMEETINGWILLBEHELDATTHEOLDBRIDGEATMIDNIGHTANDTHENEVERTHATENDSTHEMISSION", 4, new[] { 0, 1, 2, 3 }));
        break;
    case "mlkem":   // whether .NET can do ML-KEM here (a way to check our implementation)
        Console.WriteLine("MLKem.IsSupported = " + System.Security.Cryptography.MLKem.IsSupported);
        break;
    case "safer":
    {
        var keys = new[] { new byte[] { 41, 35, 190, 132, 225, 108, 214, 174, 82, 144, 73, 241, 241, 187, 233, 235 }, new byte[] { 72, 211, 143, 117, 230, 217, 29, 42, 229, 192, 247, 43, 120, 129, 135, 68, 14, 95, 80, 0, 212, 97, 141, 190 }, new byte[] { 243, 168, 141, 254, 190, 242, 235, 113, 255, 160, 208, 59, 117, 6, 140, 126, 135, 120, 115, 77, 208, 190, 130, 190, 219, 194, 70, 65, 43, 140, 250, 48 } };
        var pts = new[] { new byte[] { 179, 166, 219, 60, 135, 12, 62, 153, 36, 94, 13, 28, 6, 183, 71, 222 }, new byte[] { 123, 5, 21, 7, 59, 51, 130, 31, 24, 112, 146, 218, 100, 84, 206, 177 }, new byte[] { 127, 112, 240, 167, 84, 134, 50, 149, 170, 91, 104, 19, 11, 230, 252, 245 } };
        for (int i = 0; i < 3; i++)
        {
            var e = new global::ExtraBlockCiphers.SaferPlusEngine(keys[i]);
            var c = e.Encrypt(pts[i]);
            Console.WriteLine(i + " enc " + string.Join(",", c) + " dec " + (e.Decrypt(c).SequenceEqual(pts[i])));
        }
        break;
    }
    case "fuzzy":   // checks of the fuzzy search; with a query: the best templates for it
        Environment.ExitCode = FuzzyCommand.Run(templateFolder, args) ? 0 : 1;
        break;
    case "kat":
        Environment.ExitCode = ComponentTests.Run() ? 0 : 1;
        break;
    case "functions":
        Environment.ExitCode = FunctionsCommand.Run(templateFolder, args) ? 0 : 1;
        break;
    case "palette":
        DebugCommands.Palette(templateFolder, args[2]);
        break;
    default:
        await SelfTest.Run(templateFolder);
        break;
}
