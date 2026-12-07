using libCompEmp;

namespace libCompEmp.Tests;

public class CompanyTests : RepositoryTestsBase
{
    [Fact]
    public void AddCompany_WithoutFactory_ReturnsNull()
    {
        var result = Repo.AddCompany("Test");

        Assert.Null(result);
        Assert.Empty(Repo.Context.Companies);
    }

    [Fact]
    public void AddCompany_WithFactory_StoresCompanyWithFirstId()
    {
        Repo.FactoryRegistration(Factory);

        var company = Repo.AddCompany("Test");

        Assert.NotNull(company);
        Assert.Equal(1, company.Id);
        Assert.Equal("Test", company.Name);
        Assert.Same(company, Assert.Single(Repo.Context.Companies));
    }

    [Fact]
    public void CreateCompany_GeneratesSequentialIds()
    {
        var first = Factory.CreateCompany("First");
        var second = Factory.CreateCompany("Second");

        var third = Factory.CreateCompany("Third");

        Assert.Equal(new[] { 1, 2, 3 }, new[] { first.Id, second.Id, third.Id });
    }

    [Fact]
    public void GetCompanies_ReturnsAllCompanies()
    {
        var first = Factory.CreateCompany("First");
        var second = Factory.CreateCompany("Second");

        var companies = Repo.GetCompanies().ToArray();

        Assert.Equal(new[] { first, second }, companies);
    }

    [Fact]
    public void GetCompany_WithKnownId_ReturnsSameObject()
    {
        var company = Factory.CreateCompany("First");

        var result = Repo.GetCompany(company.Id);

        Assert.Same(company, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(42)]
    public void GetCompany_WithInvalidOrUnknownId_ReturnsNull(int id)
    {
        Factory.CreateCompany("First");

        var result = Repo.GetCompany(id);

        Assert.Null(result);
    }

    [Fact]
    public void UpdateCompany_ChangesNameAndPreservesId()
    {
        var company = Factory.CreateCompany("Old");
        var change = new Company("New", company.Id);

        var result = Repo.UpdateCompany(change);

        Assert.Same(company, result);
        Assert.Equal("New", company.Name);
        Assert.Equal(change.Id, company.Id);
    }

    [Fact]
    public void RemoveCompany_RemovesCompanyAndDetachesEmployee()
    {
        var company = Factory.CreateCompany("First");
        var employee = Factory.CreateEmployee("Ivan", company)!;

        Repo.RemoveCompany(company);

        Assert.Empty(Repo.Context.Companies);
        Assert.Empty(company.Employees);
        Assert.Null(Repo.GetCompany(company.Id));
        Assert.Null(employee.Company);
    }

    [Fact]
    public void AddCompanies_ReplacesCollectionAndAllowsClearing()
    {
        Factory.CreateCompany("Old");
        var replacement = new List<Company> { new("New", 7), new("Second", 9) };

        int added = Repo.AddCompanies(replacement);
        var stored = Repo.GetCompanies().ToArray();
        int cleared = Repo.AddCompanies([]);

        Assert.Equal(2, added);
        Assert.Equal(replacement.ToArray(), stored);
        Assert.Equal(0, cleared);
        Assert.Empty(Repo.Context.Companies);
    }

    [Fact]
    public void AddCompanies_DetachesRemovedCompanyAndPreservesRetainedCompany()
    {
        var removed = Factory.CreateCompany("Old");
        var retained = Factory.CreateCompany("Keep");
        var removedEmployee = Factory.CreateEmployee("Ivan", removed)!;
        var retainedEmployee = Factory.CreateEmployee("Alex", retained)!;
        var added = new Company("New", 3);
        var importedEmployee = new Employee("Maria", 1, 42);
        added.Employees.Add(importedEmployee);

        int count = Repo.AddCompanies([retained, added]);

        Assert.Equal(2, count);
        Assert.Null(removedEmployee.Company);
        Assert.Empty(removed.Employees);
        Assert.Null(Repo.GetCompany(removed.Id));
        Assert.Same(retainedEmployee, Repo.GetEmployee(retainedEmployee.Id, retained.Id));
        Assert.Same(retained, retainedEmployee.Company);
        Assert.Same(added, importedEmployee.Company);
        Assert.Equal(added.Id, importedEmployee.CompanyId);
    }

    [Fact]
    public void AddCompanies_RejectsInvalidIdsBeforeChangingContext()
    {
        var original = Factory.CreateCompany("Original");
        var employee = Factory.CreateEmployee("Ivan", original)!;

        Assert.Throws<ArgumentException>(() => Repo.AddCompanies(
            [new Company("A", 2), new Company("B", 2)]));
        Assert.Throws<ArgumentException>(() => Repo.AddCompanies([new Company("Zero", 0)]));
        Assert.Throws<ArgumentException>(() => Repo.AddCompanies([null!]));

        Assert.Same(original, Assert.Single(Repo.GetCompanies()));
        Assert.Same(employee, Assert.Single(original.Employees));
        Assert.Same(original, employee.Company);
    }

    [Fact]
    public void AddCompanies_RejectsSharedEmployeeAndDuplicateEmployeeIds()
    {
        var original = Factory.CreateCompany("Original");
        var first = new Company("First", 2);
        var second = new Company("Second", 3);
        var shared = new Employee("Ivan", 1, first);
        first.Employees.Add(shared);
        second.Employees.Add(shared);

        Assert.Throws<ArgumentException>(() => Repo.AddCompanies([first, second]));
        first.Employees.Add(new Employee("Maria", 1, first));
        Assert.Throws<ArgumentException>(() => Repo.AddCompanies([first]));

        Assert.Same(original, Assert.Single(Repo.GetCompanies()));
        Assert.Same(first, shared.Company);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Company_RejectsInvalidNames(string? name)
    {
        var company = new Company("Valid", 1);

        Assert.Throws<ArgumentException>(() => new Company(name!, 2));
        Assert.Throws<ArgumentException>(() => { company.Name = name!; });
        Assert.Equal("Valid", company.Name);
    }
}
