using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;

namespace wpfapp
{
    /// <summary>
    /// Логика взаимодействия для RequestEditorWindow.xaml
    /// </summary>
    public partial class RequestEditorWindow : Window
    {
        private readonly int? _requestId;
        private ServiceRequests _currentRequest;

        public bool IsSaved { get; private set; }

        public RequestEditorWindow(int? requestId)
        {
            InitializeComponent();
            _requestId = requestId;
            Loaded += RequestEditorWindow_Loaded;
        }

        private void RequestEditorWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadReferenceData();

            if (_requestId.HasValue)
            {
                LoadRequest();
            }

            UpdateHeader();
        }

        private void LoadReferenceData()
        {
            try
            {
                using (var context = new up01_8sem_2026Entities())
                {
                    var apartments = context.Apartments
                        .Include(a => a.Buildings.Addresses)
                        .OrderBy(a => a.Buildings.Addresses.FullAddress)
                        .ThenBy(a => a.ApartmentNumber)
                        .Select(a => new
                        {
                            a.ApartmentId,
                            Address = a.Buildings.Addresses.FullAddress,
                            a.ApartmentNumber
                        })
                        .ToList()
                        .Select(a => new ApartmentOption
                        {
                            ApartmentId = a.ApartmentId,
                            DisplayName = string.Format(
                                "{0}, кв. {1}",
                                a.Address,
                                a.ApartmentNumber)
                        })
                        .ToList();

                    AddressComboBox.ItemsSource = apartments;

                    var employees = context.Employees
                        .OrderBy(e => e.FullName)
                        .Select(e => new EmployeeOption
                        {
                            EmployeeId = e.EmployeeId,
                            DisplayName = e.FullName
                        })
                        .ToList();

                    employees.Insert(0, new EmployeeOption
                    {
                        EmployeeId = null,
                        DisplayName = "Не назначен"
                    });

                    EmployeeComboBox.ItemsSource = employees;
                    EmployeeComboBox.SelectedIndex = 0;

                    var statuses = context.RequestStatuses
                        .OrderBy(s => s.RequestStatusId)
                        .Select(s => new StatusOption
                        {
                            RequestStatusId = s.RequestStatusId,
                            Name = s.Name
                        })
                        .ToList();

                    StatusComboBox.ItemsSource = statuses;
                    StatusComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                ShowError("Не удалось загрузить справочники.", ex);
            }
        }

        private void LoadRequest()
        {
            try
            {
                using (var context = new up01_8sem_2026Entities())
                {
                    _currentRequest = context.ServiceRequests
                        .Include(r => r.People)
                        .FirstOrDefault(r => r.ServiceRequestId == _requestId.Value);

                    if (_currentRequest == null)
                    {
                        MessageBox.Show(
                            "Заявка не найдена. Обновите список и попробуйте снова.",
                            "Редактирование",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        Close();
                        return;
                    }

                    AddressComboBox.SelectedValue = _currentRequest.ApartmentId;
                    ApplicantTextBox.Text = _currentRequest.People.FullName;
                    PhoneTextBox.Text = string.IsNullOrWhiteSpace(_currentRequest.ContactPhone)
                        ? _currentRequest.People.Phone
                        : _currentRequest.ContactPhone;
                    ProblemTextBox.Text = _currentRequest.ProblemDescription;
                    EmployeeComboBox.SelectedValue = _currentRequest.ResponsibleEmployeeId;
                    StatusComboBox.SelectedValue = _currentRequest.RequestStatusId;
                }
            }
            catch (Exception ex)
            {
                ShowError("Не удалось загрузить заявку.", ex);
            }
        }

        private void UpdateHeader()
        {
            if (_requestId.HasValue)
            {
                Title = "Редактирование заявки";
                HeaderText.Text = "Редактирование заявки";
            }
            else
            {
                Title = "Добавление заявки";
                HeaderText.Text = "Добавление заявки";
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput())
            {
                return;
            }

            try
            {
                using (var context = new up01_8sem_2026Entities())
                {
                    var apartmentId = (int)AddressComboBox.SelectedValue;
                    var applicantName = ApplicantTextBox.Text.Trim();
                    var phone = PhoneTextBox.Text.Trim();
                    var description = ProblemTextBox.Text.Trim();
                    var employeeId = EmployeeComboBox.SelectedValue as int?;
                    var statusId = (int)StatusComboBox.SelectedValue;

                    var applicant = GetOrCreatePerson(context, applicantName, phone);

                    ServiceRequests request;
                    var isNew = !_requestId.HasValue;

                    if (isNew)
                    {
                        request = new ServiceRequests();
                        request.CreatedAt = DateTime.Now;
                        context.ServiceRequests.Add(request);
                    }
                    else
                    {
                        request = context.ServiceRequests
                            .Include(r => r.RequestHistory)
                            .FirstOrDefault(r => r.ServiceRequestId == _requestId.Value);

                        if (request == null)
                        {
                            MessageBox.Show(
                                "Заявка не найдена. Обновите список и попробуйте снова.",
                                "Сохранение",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                            return;
                        }
                    }

                    request.ApartmentId = apartmentId;
                    request.People = applicant;
                    request.ContactPhone = phone;
                    request.ProblemDescription = description;
                    request.ResponsibleEmployeeId = employeeId;
                    request.RequestStatusId = statusId;
                    request.UpdatedAt = DateTime.Now;

                    var history = new RequestHistory();
                    history.StatusId = statusId;
                    history.EmployeeId = employeeId;
                    history.ChangedAt = DateTime.Now;
                    history.Comment = isNew ? "Создание заявки" : "Изменение заявки";
                    request.RequestHistory.Add(history);

                    context.SaveChanges();
                }

                IsSaved = true;
                Close();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить заявку.", ex);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private bool ValidateInput()
        {
            if (AddressComboBox.SelectedValue == null)
            {
                MessageBox.Show(
                    "Выберите адрес и квартиру.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(ApplicantTextBox.Text))
            {
                MessageBox.Show(
                    "Введите ФИО заявителя.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(PhoneTextBox.Text))
            {
                MessageBox.Show(
                    "Введите контактный телефон заявителя.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(ProblemTextBox.Text))
            {
                MessageBox.Show(
                    "Опишите проблему для заявки.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            if (StatusComboBox.SelectedValue == null)
            {
                MessageBox.Show(
                    "Выберите статус заявки.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private People GetOrCreatePerson(up01_8sem_2026Entities context, string fullName, string phone)
        {
            var person = context.People
                .FirstOrDefault(p => p.FullName == fullName && p.Phone == phone);

            if (person != null)
            {
                return person;
            }

            person = new People();
            person.FullName = fullName;
            person.Phone = phone;
            context.People.Add(person);

            return person;
        }

        private void ShowError(string message, Exception ex)
        {
            MessageBox.Show(
                message + "\n" + ex.Message + "\nПроверьте данные и повторите попытку.",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
