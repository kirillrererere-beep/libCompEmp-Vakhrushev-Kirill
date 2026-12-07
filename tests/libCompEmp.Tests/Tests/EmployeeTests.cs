using libCompEmp;

namespace libCompEmp.Tests;

public class EmployeeTests : RepositoryTestsBase
{
    [Fact]
    public void AddEmployee_WithoutFactory_ReturnsNull()
    {
        var company = Factory.CreateCompany("Team");

        var resultByCompany = Repo.AddEmployee("Ivan", company);
        var resultById = Repo.AddEmployee("Ivan", company.Id);

        Assert.Null(resultByCompany);
        Assert.Null(resultById);
        Assert.Empty(company.Employees);
    }

    [Fact]
    public void AddEmployee_ByCompany_StoresEmployeeAndLinksCompany()
    {
        var company = Factory.CreateCompany("Team");
        Repo.FactoryRegistration(Factory);

        var employee = Repo.AddEmployee("Ivan", company);

        Assert.NotNull(employee);
        Assert.Equal(company.Id, employee.CompanyId);
        Assert.Same(company, employee.Company);
        Assert.Same(employee, Assert.Single(company.Employees));
    }

    [Fact]
    public void AddEmployee_ByCompanyId_LinksEmployeeToCompany()
    {
        var company = Factory.CreateCompany("Team");
        Repo.FactoryRegistration(Factory);

        var employee = Repo.AddEmployee("Petrov", company.Id);

        Assert.NotNull(employee);
        Assert.Equal(company.Id, employee.CompanyId);
        Assert.Same(company, employee.Company);
        Assert.Same(employee, Assert.Single(company.Employees));
    }

    [Fact]
    public void AddEmployee_UnknownCompanyOrBlankName_ReturnsNull()
    {
        var company = Factory.CreateCompany("Team");
        var unknownCompany = new Company("Unknown", 42);
        Repo.FactoryRegistration(Factory);

        var unknownId = Repo.AddEmployee("Ivan", unknownCompany.Id);
        var unknownObject = Repo.AddEmployee("Ivan", unknownCompany);
        var blankName = Repo.AddEmployee(" ", company);

        Assert.Null(unknownId);
        Assert.Null(unknownObject);
        Assert.Null(blankName);
        Assert.Empty(company.Employees);
    }

    [Fact]
    public void CreateEmployee_GeneratesIdsWithinEachCompany()
    {
        var firstCompany = Factory.CreateCompany("First");
        var secondCompany = Factory.CreateCompany("Second");

        var first = Factory.CreateEmployee("First", firstCompany)!;
        var second = Factory.CreateEmployee("Second", firstCompany)!;
        var other = Factory.CreateEmployee("Other", secondCompany)!;

        Assert.Equal(new[] { 1, 2 }, new[] { first.Id, second.Id });
        Assert.Equal(1, other.Id);
    }

    [Fact]
    public void GetEmployees_ReturnsOnlySelectedCompanyEmployees()
    {
        var company = Factory.CreateCompany("Team");
        var otherCompany = Factory.CreateCompany("Other");
        var first = Factory.CreateEmployee("First", company)!;
        var second = Factory.CreateEmployee("Second", company)!;
        Factory.CreateEmployee("Other", otherCompany);

        var employees = Repo.GetEmployees(company);

        Assert.Equal(new[] { first, second }, employees);
    }

    [Fact]
    public void GetEmployee_WithKnownIds_ReturnsSameObject()
    {
        var company = Factory.CreateCompany("Team");
        var employee = Factory.CreateEmployee("Ivan", company)!;

        var result = Repo.GetEmployee(employee.Id, company.Id);

        Assert.Same(employee, result);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, -1)]
    [InlineData(2, 1)]
    [InlineData(1, 2)]
    public void GetEmployee_WithInvalidOrUnknownIds_ReturnsNull(int employeeId, int companyId)
    {
        var company = Factory.CreateCompany("Team");
        Factory.CreateEmployee("Ivan", company);

        var result = Repo.GetEmployee(employeeId, companyId);

        Assert.Null(result);
    }

    [Fact]
    public void UpdateEmployee_ChangesNameAndPreservesIdAndCompany()
    {
        var company = Factory.CreateCompany("Team");
        var employee = Factory.CreateEmployee("Old", company)!;
        var change = new Employee("New", employee.Id, company.Id);

        var result = Repo.UpdateEmployee(change, company);

        Assert.Same(employee, result);
        Assert.Equal("New", employee.Name);
        Assert.Equal(change.Id, employee.Id);
        Assert.Same(company, employee.Company);
    }

    [Fact]
    public void RemoveEmployee_RemovesAndDetachesEmployee()
    {
        var company = Factory.CreateCompany("Team");
        var employee = Factory.CreateEmployee("Ivan", company)!;

        Repo.RemoveEmployee(employee, company);
        Repo.RemoveEmployee(employee, company);

        Assert.Empty(company.Employees);
        Assert.Null(Repo.GetEmployee(employee.Id, company.Id));
        Assert.Null(employee.Company);
    }

    [Fact]
    public void AddEmployees_ReplacesCollectionAndSetsLinks()
    {
        var company = Factory.CreateCompany("Team");
        var old = Factory.CreateEmployee("Old", company)!;
        var replacement = new Employee("New", 3, company.Id);

        int added = Repo.AddEmployees([replacement], company);
        int addedFromOwnList = Repo.AddEmployees(company.Employees, company);

        Assert.Equal(1, added);
        Assert.Equal(1, addedFromOwnList);
        Assert.Same(replacement, Assert.Single(company.Employees));
        Assert.Same(company, replacement.Company);
        Assert.Equal(company.Id, replacement.CompanyId);
        Assert.Null(old.Company);
    }

    [Fact]
    public void AddEmployees_WithEmptyList_ClearsAndDetachesEmployees()
    {
        var company = Factory.CreateCompany("Team");
        var employee = Factory.CreateEmployee("Ivan", company)!;

        int added = Repo.AddEmployees([], company);

        Assert.Equal(0, added);
        Assert.Empty(company.Employees);
        Assert.Null(employee.Company);
    }

    [Fact]
    public void AddEmployees_MovesEmployeeToReplacementCompany()
    {
        var first = Factory.CreateCompany("First");
        var second = Factory.CreateCompany("Second");
        var employee = Factory.CreateEmployee("Ivan", first)!;
        var replacement = new List<Employee> { employee };

        int added = Repo.AddEmployees(replacement, second);

        Assert.Equal(1, added);
        Assert.Empty(first.Employees);
        Assert.Same(employee, Assert.Single(second.Employees));
        Assert.Same(second, employee.Company);
        Assert.Equal(second.Id, employee.CompanyId);
    }

    [Fact]
    public void AddEmployees_RejectsDuplicateAndInvalidIdsBeforeChangingList()
    {
        var company = Factory.CreateCompany("Team");
        var original = Factory.CreateEmployee("Old", company)!;
        var first = new Employee("Ivan", 2, company.Id);
        var duplicate = new Employee("Maria", 2, company.Id);
        var invalid = new Employee("Zero", 0, company.Id);

        Assert.Throws<ArgumentException>(() => Repo.AddEmployees([first, duplicate], company));
        Assert.Throws<ArgumentException>(() => Repo.AddEmployees([first, invalid], company));
        Assert.Throws<ArgumentException>(() => Repo.AddEmployees([first, null!], company));

        Assert.Same(original, Assert.Single(company.Employees));
        Assert.Same(company, original.Company);
        Assert.Null(first.Company);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Employee_RejectsInvalidNames(string? name)
    {
        var company = Factory.CreateCompany("Team");
        var employee = new Employee("Valid", 1, company);

        Assert.Throws<ArgumentException>(() => new Employee(name!, 2, company.Id));
        Assert.Throws<ArgumentException>(() => new Employee(name!, 2, company));
        Assert.Throws<ArgumentException>(() => { employee.Name = name!; });
        Assert.Equal("Valid", employee.Name);
    }
}
