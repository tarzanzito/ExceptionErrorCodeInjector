# UpdateSourceCodeExceptions
Update C# source code exceptions by adding a unique ID at the beginning of each `Exception.Message` (e.g., `[ERR-D1F2G]`).

# UpdateSourceCodeExceptions
Update C# source code exceptions by adding a unique ID at the beginning of each `Exception.Message` (e.g., `[ERR-D1F2G]`).

#Comment
Before proceeding to production, run this utility, which checks for and adds a unique ID at the beginning of every `throw new *Exception`.
Example;
Before
*Exception("Client not found");
After
*Exception("[ERR-A1B2-C] Client not found")`;

#Visual Studio
you can configure this utility under Build -> Events -> Pre-build event.

string filePath = @"C:\Path\To\TargetFile.cs";
string originalCode = File.ReadAllText(filePath);

SyntaxTree tree = CSharpSyntaxTree.ParseText(originalCode);
SyntaxNode root = tree.GetRoot();

var rewriter = new AddErrorCodeRewriter(errorCodeHelper);
SyntaxNode updatedRoot = rewriter.Visit(root);

string updatedCode = updatedRoot.ToFullString();

if (originalCode != updatedCode)
{
    File.WriteAllText(filePath, updatedCode);
}
