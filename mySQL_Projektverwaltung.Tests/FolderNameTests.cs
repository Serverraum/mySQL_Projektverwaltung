using System.IO;
using mySQL_Projektverwaltung;
using Xunit;

namespace mySQL_Projektverwaltung.Tests
{
    public class FolderNameTests
    {
        [Theory]
        [InlineData("Projekt_[n4]", 12, "Projekt_0012")]
        [InlineData("P[n]", 7, "P7")]
        [InlineData("Projekt", 12, "Projekt12")]          // Fallback: Nummer hinten anhängen
        [InlineData("[n3]_Test", 5, "005_Test")]
        public void BuildFolderName_ReplacesPlaceholders(string pattern, long id, string expected)
        {
            Assert.Equal(expected, SettingsControl_Folder.BuildFolderName(pattern, id));
        }

        [Fact]
        public void BuildFolderName_NeverEscapesMainFolder()
        {
            string result = SettingsControl_Folder.BuildFolderName("..\\..\\Windows", 3);
            Assert.DoesNotContain("..", result);
            Assert.False(Path.IsPathRooted(result));
        }

        [Fact]
        public void SanitizeFolderName_ReplacesInvalidCharacters()
        {
            string result = SettingsControl_Folder.SanitizeFolderName("a:b*c?d");
            Assert.Equal("a_b_c_d", result);
        }

        [Fact]
        public void SanitizeFolderName_KeepsSubfolders_AndDropsDotParts()
        {
            string result = SettingsControl_Folder.SanitizeFolderName("2024/./Projekt");
            Assert.Equal("2024" + Path.DirectorySeparatorChar + "Projekt", result);
        }

        [Fact]
        public void SanitizeFolderName_AbsolutePathBecomesRelative()
        {
            string result = SettingsControl_Folder.SanitizeFolderName("C:\\Windows\\System32");
            Assert.False(Path.IsPathRooted(result));
        }
    }
}
