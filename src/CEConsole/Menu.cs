using libCompEmp;

namespace CEConsole;

internal sealed class Menu
{
    public void Run()
    {
        var repository = AppContextInitializer.CreateRepository();
        using var context = repository.Context;

        try
        {
            RunMainMenu(repository);
        }
        catch (EndOfStreamException)
        {
            ViewUtils.PrintMessage("Ввод завершён.");
        }
    }

    private static void RunMainMenu(IRepository repository)
    {
        while (true)
        {
            ViewUtils.PrintHeader("Управление компаниями и сотрудниками");
            Console.WriteLine("1. Управление компаниями");
            Console.WriteLine("2. Управление сотрудниками");
            Console.WriteLine("3. Просмотр данных");
            Console.WriteLine("4. Очистка всех данных");
            Console.WriteLine("5. Выход");

            switch (ConsoleInput.ReadInt("Выберите пункт:"))
            {
                case 1:
                    RunCompanyMenu(repository);
                    break;
                case 2:
                    RunEmployeeMenu(repository);
                    break;
                case 3:
                    PrintAllData(repository);
                    break;
                case 4:
                    ClearData(repository);
                    break;
                case 5:
                    return;
                default:
                    ViewUtils.PrintError("Выберите пункт от 1 до 5.");
                    break;
            }
        }
    }

    private static void RunCompanyMenu(IRepository repository)
    {
        while (true)
        {
            ViewUtils.PrintHeader("Управление компаниями");
            Console.WriteLine("1. Добавить компанию");
            Console.WriteLine("2. Показать список компаний");
            Console.WriteLine("3. Обновить компанию");
            Console.WriteLine("4. Удалить компанию");
            Console.WriteLine("5. Назад");

            switch (ConsoleInput.ReadInt("Выберите пункт:"))
            {
                case 1:
                    AddCompany(repository);
                    break;
                case 2:
                    var companies = repository.GetCompanies().ToArray();
                    ViewUtils.PrintMessage($"Всего компаний: {companies.Length}");
                    foreach (var company in companies)
                        ViewUtils.PrintCompanyInfo(company);
                    break;
                case 3:
                    UpdateCompany(repository);
                    break;
                case 4:
                    RemoveCompany(repository);
                    break;
                case 5:
                    return;
                default:
                    ViewUtils.PrintError("Выберите пункт от 1 до 5.");
                    break;
            }
        }
    }

    private static void RunEmployeeMenu(IRepository repository)
    {
        while (true)
        {
            ViewUtils.PrintHeader("Управление сотрудниками");
            Console.WriteLine("1. Добавить сотрудника");
            Console.WriteLine("2. Показать сотрудников");
            Console.WriteLine("3. Обновить сотрудника");
            Console.WriteLine("4. Удалить сотрудника");
            Console.WriteLine("5. Назад");

            int choice = ConsoleInput.ReadInt("Выберите пункт:");
            if (choice == 5)
                return;

            if (choice < 1 || choice > 4)
            {
                ViewUtils.PrintError("Выберите пункт от 1 до 5.");
                continue;
            }

            var company = ReadCompany(repository);
            if (company is null)
                continue;

            switch (choice)
            {
                case 1:
                    AddEmployee(repository, company);
                    break;
                case 2:
                    var employees = repository.GetEmployees(company).ToArray();
                    ViewUtils.PrintMessage($"Сотрудников: {employees.Length}");
                    foreach (var employee in employees)
                        ViewUtils.PrintEmployeeInfo(employee);
                    break;
                case 3:
                    UpdateEmployee(repository, company);
                    break;
                case 4:
                    RemoveEmployee(repository, company);
                    break;
            }
        }
    }

    private static void AddCompany(IRepository repository)
    {
        var name = ReadName("Введите название компании:");
        if (name is null)
            return;

        var company = repository.AddCompany(name);
        if (company is not null)
            ViewUtils.PrintMessage($"Компания добавлена. ID: {company.Id}.");
    }

    private static void UpdateCompany(IRepository repository)
    {
        var company = ReadCompany(repository);
        if (company is null)
            return;

        var name = ReadName("Введите новое название:");
        if (name is null)
            return;

        repository.UpdateCompany(new Company(name, company.Id));
        ViewUtils.PrintMessage("Компания обновлена.");
    }

    private static void RemoveCompany(IRepository repository)
    {
        var company = ReadCompany(repository);
        if (company is null || !Confirm($"Удалить компанию «{company.Name}» и её сотрудников (да/нет)?"))
            return;

        repository.RemoveCompany(company);
        ViewUtils.PrintMessage("Компания и её сотрудники удалены.");
    }

    private static void AddEmployee(IRepository repository, Company company)
    {
        var name = ReadName("Введите имя сотрудника:");
        if (name is null)
            return;

        var employee = repository.AddEmployee(name, company.Id);
        if (employee is not null)
            ViewUtils.PrintMessage($"Сотрудник добавлен. ID: {employee.Id}.");
    }

    private static void UpdateEmployee(IRepository repository, Company company)
    {
        var employee = ReadEmployee(repository, company);
        if (employee is null)
            return;

        var name = ReadName("Введите новое имя:");
        if (name is null)
            return;

        repository.UpdateEmployee(new Employee(name, employee.Id, company.Id), company);
        ViewUtils.PrintMessage("Сотрудник обновлён.");
    }

    private static void RemoveEmployee(IRepository repository, Company company)
    {
        var employee = ReadEmployee(repository, company);
        if (employee is null || !Confirm($"Удалить сотрудника «{employee.Name}» (да/нет)?"))
            return;

        repository.RemoveEmployee(employee, company);
        ViewUtils.PrintMessage("Сотрудник удалён.");
    }

    private static void PrintAllData(IRepository repository)
    {
        ViewUtils.PrintHeader("Просмотр данных");
        var companies = repository.GetCompanies().ToArray();
        ViewUtils.PrintMessage($"Всего компаний: {companies.Length}");
        ViewUtils.PrintMessage($"Всего сотрудников: {companies.Sum(company => company.Employees.Count)}");

        foreach (var company in companies)
        {
            Console.WriteLine();
            ViewUtils.PrintCompanyInfo(company);
            foreach (var employee in repository.GetEmployees(company))
                ViewUtils.PrintEmployeeInfo(employee);
        }
    }

    private static void ClearData(IRepository repository)
    {
        if (!Confirm("Очистить все данные (да/нет)?"))
            return;

        foreach (var company in repository.GetCompanies())
            repository.RemoveCompany(company);

        ViewUtils.PrintMessage("Все данные удалены.");
    }

    private static Company? ReadCompany(IRepository repository)
    {
        int id = ConsoleInput.ReadInt("Введите ID компании:");
        if (id <= 0)
        {
            ViewUtils.PrintError("ID компании должен быть больше нуля.");
            return null;
        }

        var company = repository.GetCompany(id);
        if (company is null)
            ViewUtils.PrintError("Компания не найдена.");

        return company;
    }

    private static Employee? ReadEmployee(IRepository repository, Company company)
    {
        int id = ConsoleInput.ReadInt("Введите ID сотрудника:");
        if (id <= 0)
        {
            ViewUtils.PrintError("ID сотрудника должен быть больше нуля.");
            return null;
        }

        var employee = repository.GetEmployee(id, company.Id);
        if (employee is null)
            ViewUtils.PrintError("Сотрудник не найден.");

        return employee;
    }

    private static string? ReadName(string prompt)
    {
        var name = ConsoleInput.ReadString(prompt);
        if (name is null)
            ViewUtils.PrintError("Значение не может быть пустым.");

        return name;
    }

    private static bool Confirm(string prompt)
    {
        bool confirmed = ConsoleInput.Confirm(prompt);
        if (!confirmed)
            ViewUtils.PrintMessage("Действие отменено.");

        return confirmed;
    }
}
