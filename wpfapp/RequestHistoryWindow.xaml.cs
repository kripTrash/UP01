using System;
using System.Collections.ObjectModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace wpfapp
{
    /// <summary>
    /// Логика взаимодействия для RequestHistoryWindow.xaml
    /// </summary>
    public partial class RequestHistoryWindow : Window
    {
        private bool _isReady;

        public RequestHistoryWindow()
        {
            InitializeComponent();
            Loaded += RequestHistoryWindow_Loaded;
        }

        private void RequestHistoryWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadFilters();
            LoadHistory();
            _isReady = true;
        }

        private void LoadFilters()
        {
            try
            {
                using (var context = new up01_8sem_2026Entities())
                {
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
                        DisplayName = "Все сотрудники"
                    });

                    EmployeeFilterComboBox.ItemsSource = employees;
                    EmployeeFilterComboBox.SelectedIndex = 0;

                    var addresses = context.Addresses
                        .OrderBy(a => a.FullAddress)
                        .Select(a => new AddressOption
                        {
                            AddressId = a.AddressId,
                            DisplayName = a.FullAddress
                        })
                        .ToList();

                    addresses.Insert(0, new AddressOption
                    {
                        AddressId = null,
                        DisplayName = "Все адреса"
                    });

                    AddressFilterComboBox.ItemsSource = addresses;
                    AddressFilterComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                ShowError("Не удалось загрузить фильтры.", ex);
            }
        }

        private void LoadHistory()
        {
            try
            {
                using (var context = new up01_8sem_2026Entities())
                {
                    var employeeId = EmployeeFilterComboBox.SelectedValue as int?;
                    var addressId = AddressFilterComboBox.SelectedValue as int?;

                    var query = context.RequestHistory
                        .Include(h => h.ServiceRequests.Apartments.Buildings.Addresses)
                        .Include(h => h.ServiceRequests.People)
                        .Include(h => h.RequestStatuses)
                        .Include(h => h.Employees)
                        .AsQueryable();

                    if (employeeId.HasValue)
                    {
                        query = query.Where(h => h.EmployeeId == employeeId.Value);
                    }

                    if (addressId.HasValue)
                    {
                        query = query.Where(h => h.ServiceRequests.Apartments.Buildings.AddressId == addressId.Value);
                    }

                    var items = query
                        .OrderByDescending(h => h.ChangedAt)
                        .ToList()
                        .Select(h => new HistoryView
                        {
                            ChangedAt = h.ChangedAt,
                            StatusName = h.RequestStatuses.Name,
                            EmployeeName = h.Employees != null ? h.Employees.FullName : "Не назначен",
                            Address = string.Format(
                                "{0}, кв. {1}",
                                h.ServiceRequests.Apartments.Buildings.Addresses.FullAddress,
                                h.ServiceRequests.Apartments.ApartmentNumber),
                            ApplicantName = h.ServiceRequests.People.FullName,
                            ProblemDescription = h.ServiceRequests.ProblemDescription,
                            Comment = h.Comment
                        })
                        .ToList();

                    HistoryGrid.ItemsSource = new ObservableCollection<HistoryView>(items);
                }
            }
            catch (Exception ex)
            {
                ShowError("Не удалось загрузить историю.", ex);
            }
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isReady)
            {
                return;
            }

            LoadHistory();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadHistory();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ShowError(string message, Exception ex)
        {
            MessageBox.Show(
                message + "\n" + ex.Message + "\nПроверьте подключение к базе данных.",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
