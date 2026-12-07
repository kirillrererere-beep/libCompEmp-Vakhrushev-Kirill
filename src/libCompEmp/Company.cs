namespace libCompEmp;

public class Company
{
    private string _name = string.Empty;

    public int Id { get; private set; }

    public string Name
    {
        get => _name;
        set => _name = ValidateName(value, nameof(value));
    }

    public List<Employee> Employees { get; set; }

    public Company(string name, int id)
    {
        _name = ValidateName(name, nameof(name));
        Id = id;
        Employees = new List<Employee>();
    }

    private static string ValidateName(string name, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Название компании не может быть пустым.", parameterName);

        return name;
    }

    // Контекст запоминается даже после удаления, чтобы отличать старые объекты от новых.
    internal ApplicationContext? OwnerContext { get; set; }
}
