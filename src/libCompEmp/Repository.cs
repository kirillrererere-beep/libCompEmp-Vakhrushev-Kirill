namespace libCompEmp;

public class Repository : IRepository
{
    private CEFactory? _factory;

    public ApplicationContext Context { get; }

    public Repository(ApplicationContext context)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void FactoryRegistration(CEFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (factory.Context != Context)
            throw new ArgumentException("Фабрика использует другой контекст.", nameof(factory));
        _factory = factory;
    }

    public Company? AddCompany(string companyName)
    {
        if (_factory is null)
            return null;

        return _factory.CreateCompany(companyName);
    }

    public int AddCompanies(List<Company> companieslist)
    {
        ArgumentNullException.ThrowIfNull(companieslist);

        // Копируем списки и проверяем весь пакет до изменения контекста.
        var companyIds = new HashSet<int>();
        var addedEmployees = new HashSet<Employee>();
        var replacements = new List<(Company Company, Employee[] Employees)>();
        foreach (var company in companieslist)
        {
            if (company is null || company.Id <= 0 || !companyIds.Add(company.Id))
                throw new ArgumentException("ID компаний должны быть уникальными и положительными.", nameof(companieslist));
            if (company.OwnerContext is not null && ResolveCompany(company) is null)
                throw new ArgumentException("Компания принадлежит другому контексту или была удалена.", nameof(companieslist));

            ValidateEmployees(company.Employees, nameof(companieslist));
            var employees = company.Employees.ToArray();
            foreach (var employee in employees)
                if (!addedEmployees.Add(employee))
                    throw new ArgumentException("Сотрудник не может принадлежать двум компаниям.", nameof(companieslist));
            replacements.Add((company, employees));
        }

        // Сохраняем связи у компаний, которые остаются в новом списке.
        foreach (var oldCompany in GetCompanies())
            if (!companieslist.Contains(oldCompany))
                RemoveCompany(oldCompany);

        Context.Companies.Clear();
        foreach (var (company, employees) in replacements)
        {
            // Входящий список мог совпадать со списком удалённой компании.
            company.Employees = employees.ToList();
            company.OwnerContext = Context;
            foreach (var employee in employees)
            {
                employee.Company = company;
                employee.CompanyId = company.Id;
                employee.OwnerContext = Context;
            }
            Context.Companies.Add(company);
        }

        return replacements.Count;
    }

    public Company? UpdateCompany(Company company)
    {
        ArgumentNullException.ThrowIfNull(company);

        var storedCompany = ResolveCompany(company);
        if (storedCompany is null)
            return null;

        storedCompany.Name = company.Name;
        return storedCompany;
    }

    public void RemoveCompany(Company company)
    {
        if (company is null)
            return;

        var storedCompany = ResolveCompany(company);
        if (storedCompany is null)
            return;

        foreach (var employee in storedCompany.Employees)
            employee.Company = null;

        storedCompany.Employees.Clear();
        Context.Companies.Remove(storedCompany);
    }

    public IEnumerable<Company> GetCompanies() => Context.Companies.ToArray();

    public Company? GetCompany(int id)
    {
        if (id <= 0)
            return null;

        return Context.Companies.FirstOrDefault(company => company.Id == id);
    }

    internal Company? ResolveCompany(Company company)
    {
        var storedCompany = GetCompany(company.Id);
        if (company.OwnerContext is not null &&
            (company.OwnerContext != Context || storedCompany != company))
            return null;

        return storedCompany;
    }

    public Employee? AddEmployee(string employeeName, Company company)
    {
        if (_factory is null)
            return null;

        return _factory.CreateEmployee(employeeName, company);
    }

    public Employee? AddEmployee(string employeeName, int companyId)
    {
        if (_factory is null)
            return null;

        return _factory.CreateEmployee(employeeName, companyId);
    }

    public int AddEmployees(List<Employee> emplist, Company company)
    {
        ArgumentNullException.ThrowIfNull(emplist);
        ArgumentNullException.ThrowIfNull(company);

        var storedCompany = ResolveCompany(company);
        if (storedCompany is null)
            throw new ArgumentException("Компания не найдена.", nameof(company));
        // Пользователь может передать текущий список сотрудников этой компании.
        var employees = emplist.ToArray();
        ValidateEmployees(employees, nameof(emplist));

        foreach (var employee in storedCompany.Employees)
            employee.Company = null;

        storedCompany.Employees.Clear();
        foreach (var employee in employees)
        {
            if (employee.Company is not null && employee.Company != storedCompany &&
                Context.Companies.Contains(employee.Company))
                employee.Company.Employees.Remove(employee);

            employee.Company = storedCompany;
            employee.CompanyId = storedCompany.Id;
            employee.OwnerContext = Context;
            storedCompany.Employees.Add(employee);
        }

        return employees.Length;
    }

    private void ValidateEmployees(IEnumerable<Employee> employees, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(employees, parameterName);
        var ids = new HashSet<int>();
        foreach (var employee in employees)
        {
            if (employee is null || employee.Id <= 0 || !ids.Add(employee.Id))
                throw new ArgumentException("ID сотрудников должны быть уникальными и положительными.", parameterName);
            if (employee.OwnerContext is not null &&
                (employee.OwnerContext != Context || employee.Company is null ||
                 !Context.Companies.Contains(employee.Company) ||
                 !employee.Company.Employees.Contains(employee)))
                throw new ArgumentException("Сотрудник принадлежит другому контексту или был удалён.", parameterName);
            if (employee.Company?.OwnerContext is not null &&
                (employee.Company.OwnerContext != Context || !Context.Companies.Contains(employee.Company)))
                throw new ArgumentException("Сотрудник связан с чужой или удалённой компанией.", parameterName);
        }
    }

    public Employee? UpdateEmployee(Employee employee, Company company)
    {
        ArgumentNullException.ThrowIfNull(employee);
        ArgumentNullException.ThrowIfNull(company);

        var storedEmployee = ResolveEmployee(employee, company);
        if (storedEmployee is null)
            return null;

        storedEmployee.Name = employee.Name;
        return storedEmployee;
    }

    public void RemoveEmployee(Employee employee, Company company)
    {
        if (employee is null || company is null)
            return;

        var storedCompany = ResolveCompany(company);
        if (storedCompany is null)
            return;
        var storedEmployee = ResolveEmployee(employee, storedCompany);
        if (storedEmployee is null)
            return;

        storedCompany.Employees.Remove(storedEmployee);
        storedEmployee.Company = null;
    }

    private Employee? ResolveEmployee(Employee employee, Company company)
    {
        var storedCompany = ResolveCompany(company);
        if (storedCompany is null || employee.CompanyId != storedCompany.Id)
            return null;
        if (employee.Company is not null && ResolveCompany(employee.Company) != storedCompany)
            return null;

        var storedEmployee = GetEmployee(employee.Id, storedCompany.Id);
        if (employee.OwnerContext is not null &&
            (employee.OwnerContext != Context || storedEmployee != employee))
            return null;

        return storedEmployee;
    }

    public IEnumerable<Employee> GetEmployees(Company company)
    {
        if (company is null)
            return Array.Empty<Employee>();

        var storedCompany = ResolveCompany(company);
        if (storedCompany is null)
            return Array.Empty<Employee>();

        return storedCompany.Employees.ToArray();
    }

    public Employee? GetEmployee(int employeeId, int companyId)
    {
        if (employeeId <= 0 || companyId <= 0)
            return null;

        var company = GetCompany(companyId);
        if (company is null)
            return null;

        return company.Employees.FirstOrDefault(employee => employee.Id == employeeId);
    }
}
