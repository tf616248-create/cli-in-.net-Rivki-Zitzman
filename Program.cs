using System.CommandLine;
using System.CommandLine.Invocation;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

var bundleCommand = new Command("bundle", "Bundle code files to a single file");

var inputOption = new Option<string>(
    new[] { "--input", "-i" },
    "The input directory containing code files")
{ IsRequired = true };
var outputOption = new Option<string>(
    new[] { "--output", "-o" },
    "The output file path")
{ IsRequired = true };
var languagesOption = new Option<string>(
    new[] { "--languages", "-l" },
    "Comma-separated list of programming languages to include (e.g., python,javascript,csharp)")
{ IsRequired = true };
var noteOption = new Option<bool>(
    new[] { "--note", "-n" },
    "Include notes with original file names and paths")
{ IsRequired = false };
var sortOption = new Option<string>(
    new[] { "--sort", "-s" },
    "Sort files by 'name' (alphabetical) or 'type' (file extension)")
{ IsRequired = false };
var removeEmptyLinesOption = new Option<bool>(
    new[] { "--remove-empty-lines", "-r" },
    "Remove empty lines from the source code")
{ IsRequired = false };
var authorOption = new Option<string>(
    new[] { "--author", "-a" },
    "Name of the author to include in the bundle")
{ IsRequired = false };

bundleCommand.AddOption(inputOption);
bundleCommand.AddOption(outputOption);
bundleCommand.AddOption(languagesOption);
bundleCommand.AddOption(noteOption);
bundleCommand.AddOption(sortOption);
bundleCommand.AddOption(removeEmptyLinesOption);
bundleCommand.AddOption(authorOption);

bundleCommand.SetHandler<string, string, string, bool, string, bool, string>(
    async (inputDir, outputFile, languages, includeNotes, sort, removeEmptyLines, author) =>
    {
        if (!Directory.Exists(inputDir))
        {
            Console.WriteLine("Error: The input directory does not exist.");
            return;
        }

        var outputDir = Path.GetDirectoryName(outputFile);
        if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
        {
            Console.WriteLine("Error: The output directory does not exist.");
            return;
        }

        try
        {
            var langList = languages.Split(',', StringSplitOptions.RemoveEmptyEntries);
            var languageExtensions = new Dictionary<string, string>
            {
                { "python", ".py" },
                { "javascript", ".js" },
                { "csharp", ".cs" }
            };

            // בדיקת תקינות של השפות
            var invalidLanguages = langList.Where(lang => !languageExtensions.ContainsKey(lang)).ToList();
            if (invalidLanguages.Any() && !langList.Contains("all"))
            {
                Console.WriteLine($"Error: The following languages are not supported: {string.Join(", ", invalidLanguages)}");
                return;
            }

            List<string> files;

            // שינוי כאן כדי לאפשר סריקת תיקיות משנה
            if (langList.Contains("all"))
            {
                files = Directory.GetFiles(inputDir, "*.*", SearchOption.AllDirectories).Where(file =>
                    languageExtensions.Values.Any(ext => file.EndsWith(ext))).ToList();
            }
            else
            {
                var selectedExtensions = langList
                    .Where(lang => languageExtensions.ContainsKey(lang))
                    .Select(lang => languageExtensions[lang])
                    .ToList();

                // גם כאן השתמשנו ב-SearchOption.AllDirectories
                files = selectedExtensions.SelectMany(ext => Directory.GetFiles(inputDir, $"*{ext}", SearchOption.AllDirectories)).ToList();
            }

            // סינון קבצים מתיקיות bin ו-debug
            files = files.Where(file => !file.Contains(Path.Combine(inputDir, "bin"))
                                    && !file.Contains(Path.Combine(inputDir, "debug")))
                         .ToList();

            if (string.IsNullOrEmpty(sort))
            {
                sort = "name";
            }

            if (sort == "type")
            {
                files = files.OrderBy(file => Path.GetExtension(file)).ThenBy(file => file).ToList();
            }
            else
            {
                files = files.OrderBy(file => file).ToList();
            }

            using (var outputStream = new FileStream(outputFile, FileMode.Create))
            using (var writer = new StreamWriter(outputStream))
            {
                if (!string.IsNullOrEmpty(author))
                {
                    writer.WriteLine($"# Author: {author}");
                }

                foreach (var file in files)
                {
                    if (includeNotes)
                    {
                        var relativePath = Path.GetRelativePath(inputDir, file);
                        writer.WriteLine($"# Original file: {relativePath}");
                    }

                    var content = File.ReadAllText(file);

                    if (removeEmptyLines)
                    {
                        content = string.Join(Environment.NewLine, content.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries));
                    }

                    writer.WriteLine(content);
                    writer.WriteLine("// End of file: " + file);
                }
            }
            Console.WriteLine($"Bundled {files.Count} files into {outputFile}");
        }
        catch (IOException ioEx)
        {
            Console.WriteLine("An error occurred while accessing the file system. Please check your file paths and permissions.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("An unexpected error occurred: " + ex.Message);
        }
    }, inputOption, outputOption, languagesOption, noteOption, sortOption, removeEmptyLinesOption, authorOption);

var createRspCommand = new Command("create-rsp", "Create a response file for the bundle command");
var responseFileOption = new Option<string>(
    new[] { "--response-output", "-r" },
    "The output response file path")
{ IsRequired = true };

createRspCommand.AddOption(responseFileOption);

createRspCommand.SetHandler<string>(
    async (outputFile) =>
    {
        var inputDir = PromptForInput("Enter input directory:");
        var outputFilePath = PromptForInput("Enter output file path:");
        var languages = PromptForInput("Enter programming languages (comma-separated):");
        var includeNotes = PromptForInput("Include notes? (true/false):");
        var sort = PromptForInput("Sort by (name/type):");
        var removeEmptyLines = PromptForInput("Remove empty lines? (true/false):");
        var author = PromptForInput("Enter author name (optional):");

        var responseContent = $"dotnet bundle --input \"{inputDir}\" --output \"{outputFilePath}\" --languages \"{languages}\" --note {includeNotes} --sort \"{sort}\" --remove-empty-lines {removeEmptyLines} --author \"{author}\"";

        await File.WriteAllTextAsync(outputFile, responseContent);
        Console.WriteLine($"Response file created at {outputFile}");
    }, responseFileOption);

string PromptForInput(string question)
{
    Console.WriteLine(question);
    return Console.ReadLine();
}

var rootCommand = new RootCommand("Root command for File Bundle CLI");
rootCommand.AddCommand(bundleCommand);
rootCommand.AddCommand(createRspCommand);
await rootCommand.InvokeAsync(args);



dotnet bundle --input "נתיב לתיקיית הקלט" --output "נתיב לקובץ הפלט" --languages "python,javascript" --note true --sort "name" --remove-empty-lines false --author "Your Name"
