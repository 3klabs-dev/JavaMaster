using JavaMaster.Api.Services;

namespace JavaMaster.Api.Tests.Services;

public class ProjectCheckerTests
{
    private const string Code = """
        class Main {
            public static void main(String[] args) {
                System.out.println("Student Information");
                String name = "Alex";
                int age = 20;
                double gpa = 3.5;
                int unitsEnrolled = 6 + 18;
                System.out.println("Name: " + name);
                System.out.println("Age: " + age);
                System.out.println("GPA: " + gpa);
                System.out.println("Units enrolled: " + unitsEnrolled);
            }
        }
        """;

    private const string Output =
        "Student Information\nName: Alex\nAge: 20\nGPA: 3.5\nUnits enrolled: 24";

    [Fact]
    public void CorrectProject_Passes()
    {
        Assert.True(ProjectChecker.IsCorrect(Code, Output));
    }

    [Fact]
    public void MissingRequiredVariable_Fails()
    {
        var code = Code.Replace("        double gpa = 3.5;\n", "");
        Assert.False(ProjectChecker.IsCorrect(code, Output));
    }

    [Fact]
    public void WrongUnitsOutput_Fails()
    {
        Assert.False(ProjectChecker.IsCorrect(Code, Output.Replace("24", "25")));
    }

    [Fact]
    public void EmptyOutput_Fails()
    {
        Assert.False(ProjectChecker.IsCorrect(Code, ""));
    }
}
