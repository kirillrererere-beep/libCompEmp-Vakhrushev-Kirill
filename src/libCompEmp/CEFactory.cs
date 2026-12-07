namespace libCompEmp;

public class CEFactory : IDisposable
{
    private readonly Repository _repo;
    private bool _disposed;

    public CEFactory(Repository repository)
    {
        _repo = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public Company CreateCompany(string companyName)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var companies = _repo.Context.Companies;
        int id = 1;
        if (companies.Count > 0)
            id = checked(companies.Max(company => company.Id) + 1);
        var company = new Company(companyName, id);
        company.OwnerContext = _repo.Context;
        companies.Add(company);
        return company;
    }

    public Employee? CreateEmployee(string employeeName, int companyId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var company = _repo.GetCompany(companyId);
        if (company is null || string.IsNullOrWhiteSpace(employeeName))
            return null;

        int id = 1;
        if (company.Employees.Count > 0)
            id = checked(company.Employees.Max(employee => employee.Id) + 1);
        var employee = new Employee(employeeName, id, company);
        employee.OwnerContext = _repo.Context;
        company.Employees.Add(employee);
        return employee;
    }

    public Employee? CreateEmployee(string employeeName, Company company)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (company is null || _repo.ResolveCompany(company) is null)
            return null;

        return CreateEmployee(employeeName, company.Id);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        GC.SuppressFinalize(this);
    }

    internal ApplicationContext Context => _repo.Context;
}
