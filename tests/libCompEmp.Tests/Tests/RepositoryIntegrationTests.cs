using libCompEmp;

namespace libCompEmp.Tests;

public class RepositoryIntegrationTests : RepositoryTestsBase
{
    [Fact]
    public void MultipleCompaniesAndEmployees_AreVisibleThroughSameRepository()
    {
        Repo.FactoryRegistration(Factory);

        var first = Repo.AddCompany("First")!;
        var second = Repo.AddCompany("Second")!;
        var ivan = Repo.AddEmployee("Ivan", first)!;
        var maria = Repo.AddEmployee("Maria", first.Id)!;
        var alex = Repo.AddEmployee("Alex", second.Id)!;

        Assert.Equal(new[] { first, second }, Repo.Context.Companies.ToArray());
        Assert.Same(first, Repo.GetCompany(first.Id));
        Assert.Same(second, Repo.GetCompany(second.Id));
        Assert.Same(first, ivan.Company);
        Assert.Same(first, maria.Company);
        Assert.Same(second, alex.Company);
        Assert.Same(ivan, Repo.GetEmployee(ivan.Id, first.Id));
        Assert.Same(maria, Repo.GetEmployee(maria.Id, first.Id));
        Assert.Same(alex, Repo.GetEmployee(alex.Id, second.Id));
        Assert.Equal(new[] { ivan, maria }, Repo.GetEmployees(first));
        Assert.Same(alex, Assert.Single(Repo.GetEmployees(second)));
    }

    [Fact]
    public void RemoveCompany_DetachesEveryEmployeeAndPreservesOtherCompany()
    {
        Repo.FactoryRegistration(Factory);
        var company = Repo.AddCompany("Cascade")!;
        var other = Repo.AddCompany("Other")!;
        var first = Repo.AddEmployee("First", company)!;
        var second = Repo.AddEmployee("Second", company)!;
        var retained = Repo.AddEmployee("Retained", other)!;

        Repo.RemoveCompany(new Company(company.Name, company.Id));

        Assert.Null(Repo.GetCompany(company.Id));
        Assert.Null(Repo.GetEmployee(first.Id, company.Id));
        Assert.Null(Repo.GetEmployee(second.Id, company.Id));
        Assert.Empty(company.Employees);
        Assert.Null(first.Company);
        Assert.Null(second.Company);
        Assert.Same(retained, Repo.GetEmployee(retained.Id, other.Id));
        Assert.Same(other, retained.Company);
    }

    [Fact]
    public void DisposeFactory_BlocksAllCreationMethods()
    {
        var company = Factory.CreateCompany("Team");
        Repo.FactoryRegistration(Factory);

        Factory.Dispose();

        Assert.Throws<ObjectDisposedException>(() => Repo.AddCompany("Blocked"));
        Assert.Throws<ObjectDisposedException>(() => Repo.AddEmployee("Blocked", company));
        Assert.Throws<ObjectDisposedException>(() => Repo.AddEmployee("Blocked", company.Id));
    }

    [Fact]
    public void MissingAndNullArguments_FollowRepositoryContract()
    {
        var missing = new Company("Missing", 42);
        var employee = new Employee("Ivan", 1, missing.Id);

        Assert.Throws<ArgumentNullException>(() => Repo.AddCompanies(null!));
        Assert.Throws<ArgumentNullException>(() => Repo.UpdateCompany(null!));
        Assert.Throws<ArgumentNullException>(() => Repo.AddEmployees(null!, missing));
        Assert.Throws<ArgumentNullException>(() => Repo.AddEmployees([], null!));
        Assert.Throws<ArgumentNullException>(() => Repo.UpdateEmployee(null!, missing));
        Assert.Null(Repo.UpdateCompany(missing));
        Assert.Null(Repo.UpdateEmployee(employee, missing));
        Assert.Empty(Repo.GetEmployees(null!));
        Repo.RemoveCompany(null!);
        Repo.RemoveCompany(missing);
        Repo.RemoveEmployee(employee, missing);
        Assert.Empty(Repo.Context.Companies);
    }

    [Fact]
    public void AddCompanies_PreservesEmployeesInSharedReplacementList()
    {
        var old = Factory.CreateCompany("Old");
        var employee = Factory.CreateEmployee("Ivan", old)!;
        var replacement = new Company("New", old.Id) { Employees = old.Employees };

        int count = Repo.AddCompanies([replacement]);

        Assert.Equal(1, count);
        Assert.Same(replacement, Assert.Single(Repo.GetCompanies()));
        Assert.Same(employee, Assert.Single(replacement.Employees));
        Assert.Empty(old.Employees);
        Assert.Same(employee, Repo.GetEmployee(employee.Id, replacement.Id));
        Assert.Same(replacement, employee.Company);
        Assert.Equal(replacement.Id, employee.CompanyId);
    }

    [Fact]
    public void AddCompanies_InvalidLastCompanyPreservesEveryOldLinkAndEmptyBatchClears()
    {
        var old = Factory.CreateCompany("Old");
        var second = Factory.CreateCompany("Second");
        var employee = Factory.CreateEmployee("Ivan", old)!;
        var other = Factory.CreateEmployee("Maria", second)!;
        var replacement = new Company("New", old.Id) { Employees = old.Employees };

        Assert.Throws<ArgumentException>(() => Repo.AddCompanies(
            [replacement, new Company("Duplicate ID", replacement.Id)]));
        Assert.Equal(new[] { old, second }, Repo.GetCompanies());
        Assert.Same(employee, Assert.Single(old.Employees));
        Assert.Same(employee, Assert.Single(replacement.Employees));
        Assert.Same(other, Assert.Single(second.Employees));
        Assert.Same(employee, Repo.GetEmployee(employee.Id, old.Id));
        Assert.Same(other, Repo.GetEmployee(other.Id, second.Id));
        Assert.Same(old, employee.Company);
        Assert.Same(second, other.Company);

        Assert.Equal(0, Repo.AddCompanies([]));
        Assert.Empty(Repo.GetCompanies());
        Assert.Empty(old.Employees);
        Assert.Empty(second.Employees);
        Assert.Null(employee.Company);
        Assert.Null(other.Company);
        Assert.Null(Repo.GetEmployee(employee.Id, old.Id));
    }

    [Fact]
    public void FactoryRegistration_RejectsForeignFactoryAndKeepsPreviousRegistration()
    {
        Repo.FactoryRegistration(Factory);
        using var otherContext = new ApplicationContext();
        var otherRepo = new Repository(otherContext);
        using var foreignFactory = new CEFactory(otherRepo);
        var other = foreignFactory.CreateCompany("Other");
        var employee = foreignFactory.CreateEmployee("Maria", other)!;

        Assert.Throws<ArgumentException>(() => Repo.FactoryRegistration(foreignFactory));
        var company = Repo.AddCompany("Local")!;
        var local = Repo.AddEmployee("Ivan", company)!;

        Assert.Same(company, Assert.Single(Repo.GetCompanies()));
        Assert.Same(local, Repo.GetEmployee(local.Id, company.Id));
        Assert.Same(company, local.Company);
        Assert.Same(other, Assert.Single(otherRepo.GetCompanies()));
        Assert.Same(employee, Assert.Single(other.Employees));
        Assert.Same(employee, otherRepo.GetEmployee(employee.Id, other.Id));
        Assert.Same(other, employee.Company);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EmployeeFromAnotherCompany_CannotChangeEmployeeWithSameLocalId(bool remove)
    {
        var first = Factory.CreateCompany("First");
        var second = Factory.CreateCompany("Second");
        var local = Factory.CreateEmployee("Ivan", first)!;
        var other = Factory.CreateEmployee("Maria", second)!;
        Assert.Equal(local.Id, other.Id);

        if (remove)
            Repo.RemoveEmployee(other, first);
        else
            Assert.Null(Repo.UpdateEmployee(other, first));

        Assert.Equal("Ivan", local.Name);
        Assert.Equal("Maria", other.Name);
        Assert.Same(local, Assert.Single(first.Employees));
        Assert.Same(other, Assert.Single(second.Employees));
        Assert.Same(local, Repo.GetEmployee(local.Id, first.Id));
        Assert.Same(other, Repo.GetEmployee(other.Id, second.Id));
        Assert.Same(first, local.Company);
        Assert.Same(second, other.Company);
    }

    [Theory]
    [InlineData("update")]
    [InlineData("remove")]
    [InlineData("addEmployee")]
    [InlineData("addEmployees")]
    [InlineData("addCompanies")]
    public void StaleCompany_CannotOperateOnReusedId(string operation)
    {
        Repo.FactoryRegistration(Factory);
        var old = Repo.AddCompany("Old")!;
        var removed = Repo.AddEmployee("Removed", old)!;
        Repo.RemoveCompany(old);
        var current = Repo.AddCompany("Current")!;
        var employee = Repo.AddEmployee("Ivan", current)!;
        Assert.Equal(old.Id, current.Id);

        if (operation == "update")
            Assert.Null(Repo.UpdateCompany(old));
        else if (operation == "remove")
            Repo.RemoveCompany(old);
        else if (operation == "addEmployee")
            Assert.Null(Repo.AddEmployee("Unexpected", old));
        else if (operation == "addEmployees")
            Assert.Throws<ArgumentException>(() => Repo.AddEmployees([], old));
        else
            Assert.Throws<ArgumentException>(() => Repo.AddCompanies([old]));

        Assert.Same(current, Assert.Single(Repo.GetCompanies()));
        Assert.Same(current, Repo.GetCompany(current.Id));
        Assert.Equal("Current", current.Name);
        Assert.Same(employee, Assert.Single(current.Employees));
        Assert.Same(employee, Repo.GetEmployee(employee.Id, current.Id));
        Assert.Same(current, employee.Company);
        Assert.Empty(old.Employees);
        Assert.Null(removed.Company);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StaleEmployee_CannotChangeNewEmployeeWithReusedId(bool remove)
    {
        var company = Factory.CreateCompany("Team");
        var old = Factory.CreateEmployee("Old", company)!;
        Repo.RemoveEmployee(old, company);
        var current = Factory.CreateEmployee("Current", company)!;
        Assert.Equal(old.Id, current.Id);

        if (remove)
            Repo.RemoveEmployee(old, company);
        else
            Assert.Null(Repo.UpdateEmployee(old, company));

        Assert.Equal("Current", current.Name);
        Assert.Null(old.Company);
        Assert.Same(current, Assert.Single(company.Employees));
        Assert.Same(current, Repo.GetEmployee(current.Id, company.Id));
        Assert.Same(company, current.Company);
    }

    [Fact]
    public void DetachedRequestObjects_CanStillUpdateAndRemoveCurrentRecordsById()
    {
        var company = Factory.CreateCompany("Team");
        var employee = Factory.CreateEmployee("Ivan", company)!;
        var companyRequest = new Company("Renamed", company.Id);
        var employeeRequest = new Employee("Alex", employee.Id, company.Id);
        Assert.Same(company, Repo.UpdateCompany(companyRequest));
        Assert.Same(employee, Repo.UpdateEmployee(employeeRequest, companyRequest));
        Assert.Equal("Renamed", company.Name);
        Assert.Equal("Alex", employee.Name);
        Assert.Same(employee, Repo.GetEmployee(employee.Id, company.Id));
        Assert.Same(company, employee.Company);
        Repo.RemoveEmployee(employeeRequest, companyRequest);
        Assert.Empty(company.Employees);
        Assert.Null(employee.Company);
        Assert.Null(Repo.GetEmployee(employee.Id, company.Id));
        Repo.RemoveCompany(companyRequest);
        Assert.Empty(Repo.GetCompanies());
    }

    [Fact]
    public void AddEmployees_RejectsPreviouslyRemovedEmployeeWithReusedId()
    {
        var company = Factory.CreateCompany("Team");
        var old = Factory.CreateEmployee("Old", company)!;
        Repo.RemoveEmployee(old, company);
        var current = Factory.CreateEmployee("Current", company)!;

        Assert.Throws<ArgumentException>(() => Repo.AddEmployees([old], company));

        Assert.Same(current, Assert.Single(company.Employees));
        Assert.Same(current, Repo.GetEmployee(current.Id, company.Id));
        Assert.Same(company, current.Company);
        Assert.Null(old.Company);
    }

    [Fact]
    public void AddCompanies_CopiesAnEmptySharedListBeforeLaterEmployeeCreation()
    {
        using var otherContext = new ApplicationContext();
        var otherRepo = new Repository(otherContext);
        using var otherFactory = new CEFactory(otherRepo);
        var foreign = otherFactory.CreateCompany("Foreign");
        var imported = new Company("Imported", 1) { Employees = foreign.Employees };

        Assert.Equal(1, Repo.AddCompanies([imported]));
        var employee = Factory.CreateEmployee("Ivan", imported)!;

        Assert.Same(imported, Assert.Single(Repo.GetCompanies()));
        Assert.Same(employee, Assert.Single(imported.Employees));
        Assert.Same(employee, Repo.GetEmployee(employee.Id, imported.Id));
        Assert.Same(imported, employee.Company);
        Assert.Empty(foreign.Employees);
        Assert.Same(foreign, Assert.Single(otherRepo.GetCompanies()));
        Assert.Null(otherRepo.GetEmployee(employee.Id, foreign.Id));
    }

    [Theory]
    [InlineData("company")]
    [InlineData("sharedList")]
    [InlineData("employee")]
    [InlineData("employeeLink")]
    [InlineData("targetCompany")]
    public void BulkImport_RejectsForeignObjectsWithoutChangingEitherContext(string kind)
    {
        var local = Factory.CreateCompany("Local");
        var localEmployee = Factory.CreateEmployee("Ivan", local)!;
        using var otherContext = new ApplicationContext();
        var otherRepo = new Repository(otherContext);
        using var otherFactory = new CEFactory(otherRepo);
        var foreign = otherFactory.CreateCompany("Foreign");
        var foreignEmployee = otherFactory.CreateEmployee("Maria", foreign)!;
        var imported = new Company("Imported", 7) { Employees = foreign.Employees };
        var linked = new Employee("Linked", 8, foreign);

        // The invalid entry is last: even the earlier valid input cannot be committed.
        if (kind == "company")
            Assert.Throws<ArgumentException>(() => Repo.AddCompanies([new Company("Valid", 9), foreign]));
        else if (kind == "sharedList")
            Assert.Throws<ArgumentException>(() => Repo.AddCompanies([new Company("Valid", 9), imported]));
        else if (kind == "employee")
            Assert.Throws<ArgumentException>(() => Repo.AddEmployees([new Employee("Valid", 9, local.Id), foreignEmployee], local));
        else if (kind == "employeeLink")
            Assert.Throws<ArgumentException>(() => Repo.AddEmployees([linked], local));
        else
            Assert.Throws<ArgumentException>(() => Repo.AddEmployees([], foreign));

        Assert.Same(local, Assert.Single(Repo.GetCompanies()));
        Assert.Same(foreign, Assert.Single(otherRepo.GetCompanies()));
        Assert.Same(localEmployee, Assert.Single(local.Employees));
        Assert.Same(foreignEmployee, Assert.Single(foreign.Employees));
        Assert.Same(localEmployee, Repo.GetEmployee(localEmployee.Id, local.Id));
        Assert.Same(foreignEmployee, otherRepo.GetEmployee(foreignEmployee.Id, foreign.Id));
        Assert.Same(local, localEmployee.Company);
        Assert.Same(foreign, foreignEmployee.Company);
        Assert.Equal(local.Id, localEmployee.CompanyId);
        Assert.Equal(foreign.Id, foreignEmployee.CompanyId);
    }
}
