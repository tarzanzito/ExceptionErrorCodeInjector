using System;
using Xunit;
using ExceptionErrorCodeInjector;
using System.ComponentModel;
//ExceptionErrorCodeInjector.   internal interface IErrorCodeProvider
//ExceptionErrorCodeInjector

namespace ExceptionErrorCodeInjectorTests
{
    public class ErrorCodeSyntaxRewriterTests
    {
        private const string CodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]-";

        [Fact]
        public void Rewriter_Process()
        {
            IErrorCodeProvider errorCodeProvider = new ErrorCodeRegexProvider(CodePattern);

            Assert.NotNull(errorCodeProvider);

            string originalSourceCode = """
                namespaces B34F-D19280F7B1CD
                {
                    public class E31D-008E8D4917AF
                    {
                        public void 565C-1C18CDB88F5E(bool flag)
                        {
                            if (flag)
                                throw new();
                        }
                    }
                }
                """;

            ErrorCodeSyntaxRewriter rewriter = new(errorCodeProvider);
            ExceptionErrorCodeRewriterResult result = rewriter.Process("fileInfo.FullName", "rootDirectoryInfo.FullName", originalSourceCode);

            Assert.True(result.HasChanges);


            Assert.True(result.Statistics.UpdatedCount == 1);
        }

        /////////////////////////////////////////////////////

        [Theory]
        [MemberData(nameof(SourceCodeCases))]
        public void Rewriter_Process2(string originalSourceCode, bool expectedHasChanges, int expectedUpdatedCount)
        {
            IErrorCodeProvider errorCodeProvider = new ErrorCodeRegexProvider(CodePattern);
            ErrorCodeSyntaxRewriter rewriter = new(errorCodeProvider);

            ExceptionErrorCodeRewriterResult result = rewriter.Process(
                "fileInfo.FullName",
                "rootDirectoryInfo.FullName",
                originalSourceCode);

            Assert.Equal(expectedHasChanges, result.HasChanges);
            Assert.Equal(expectedUpdatedCount, result.Statistics.UpdatedCount);
        }

        //public static TheoryData<string, bool, int> SourceCodeCases => new()
        public static TheoryData<string, bool, int> SourceCodeCases
        {
            get
            {
                return new()
                {
                    {
                        """
                        namespace SampleNamespace
                        {
                            public class SampleClass
                            {
                                public void Run(bool flag)
                                {
                                    if (flag)
                                        throw new();
                                    if (flag)
                                        throw new("My Message");
                                                        }
                            }
                        }
                        """,
                        true,
                        2
                    },
                    {
                    """
                        namespace SampleNamespace
                        {
                          public void Run(bool flag)
                                {
                                    if (flag)
                                        throw new Exception();
                                    if (flag)
                                        throw new Exception("My Message.");
                                                        }
                        }
                        """,
                        true,
                        2
                    }

                };
            }
        }
        
        /////////////////////////////////////

        [Theory]
        [InlineData("TestData/Single1.cs", true, 1)]
        [InlineData("TestData/Single2.cs", false, 1)]
        public void Rewriter_Process3(
        string relativePath,
        bool expectedHasChanges,
        int expectedUpdatedCount)
        {
            string originalSourceCode = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, relativePath));
            IErrorCodeProvider errorCodeProvider = new ErrorCodeRegexProvider(CodePattern);
            ErrorCodeSyntaxRewriter rewriter = new(errorCodeProvider);

            ExceptionErrorCodeRewriterResult result = rewriter.Process(
                "fileInfo.FullName",
                "rootDirectoryInfo.FullName",
                originalSourceCode);

            Assert.Equal(expectedHasChanges, result.HasChanges);
            Assert.Equal(expectedUpdatedCount, result.Statistics.UpdatedCount);
        }

        /////////////////////////////////////////////////////////
        public static TheoryData<FileInfo, DirectoryInfo> CasosDeTeste => new()
{
    { new FileInfo(@"e:\xx.xx"), new DirectoryInfo(@"e:\") }
};

        //[Theory]
        //[MemberData(nameof(CasosDeTeste))]
        //[InlineData("[ERR-A1B2C]-", true)]
        //[InlineData("[ERR-A1B2C]", false)]
        //[InlineData("[ERR-A1B2C]-Disk failure", true)]
        //[InlineData("Prefix [ERR-Z9Y8X]-", false)]
        //[InlineData("[ERR-Z9Y8X]-Suffix", true)]
        //[InlineData("Prefix [ERR-Z9Y8X]-Sufixo", false)]
        //public void ProcessFile(FileInfo fileInfo, DirectoryInfo rootDirectoryInfo)//, IErrorCodeProvider errorCodeProvider, bool backupFiles, bool dryRun)
        //{
            ////2. read file
            //SourceCodeFileData sourceCodeFileData = Program.ReadSourceFile(fileInfo);

            ////3. Process Source Code (CORE)
            //string originalSourceCode = sourceCodeFileData.Content;
            //ErrorCodeSyntaxRewriter rewriter = new(errorCodeProvider);
            //ExceptionErrorCodeRewriterResult result = rewriter.Process(fileInfo.FullName, rootDirectoryInfo.FullName, originalSourceCode);

            ////4. Rewrite file with new content
            //if (result.HasChanges && !dryRun)
            //{
            //    SourceCodeFileData newSourceCodeFileData = new(sourceCodeFileData.FileInfo, sourceCodeFileData.Encoding, result.ContentFiletResult);
            //    Program.RewriteSourceFile(newSourceCodeFileData);
            //}

            //return result.Statistics;
        //}

    }
}