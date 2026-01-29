using System;
using System.Collections.ObjectModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace wpfapp
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private ObservableCollection<ServiceRequestView> _requests;
        private ObservableCollection<AddressView> _addresses;
        private ObservableCollection<PartnerView> _partners;
        private ObservableCollection<EmployeeView> _employees;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadAll();
        }

        private void LoadAll()
        {
            LoadRequests();
            LoadAddresses();
            LoadPartners();
            LoadEmployees();
        }

        private void LoadRequests()
        {
            try
            {
                using (var context = new up01_8sem_2026Entities())
                {
                    var items = context.ServiceRequests
                        .Include(r => r.Apartments.Buildings.Addresses)
                        .Include(r => r.People)
                        .Include(r => r.Employees)
                        .Include(r => r.RequestStatuses)
                        .OrderByDescending(r => r.CreatedAt)
                        .ToList()
                        .Select(r => new ServiceRequestView
                        {
                            ServiceRequestId = r.ServiceRequestId,
                            Address = string.Format(
                                "{0}, кв. {1}",
                                r.Apartments.Buildings.Addresses.FullAddress,
                                r.Apartments.ApartmentNumber),
                            ApplicantName = r.People.FullName,
                            ContactPhone = string.IsNullOrWhiteSpace(r.ContactPhone)
                                ? r.People.Phone
                                : r.ContactPhone,
                            ProblemDescription = r.ProblemDescription,
                            EmployeeName = r.Employees != null
                                ? r.Employees.FullName
                                : "Не назначен",
                            StatusName = r.RequestStatuses.Name,
                            CreatedAt = r.CreatedAt,
                            UpdatedAt = r.UpdatedAt
                        })
                        .ToList();

                    _requests = new ObservableCollection<ServiceRequestView>(items);
                    RequestsGrid.ItemsSource = _requests;
                }
            }
            catch (Exception ex)
            {
                ShowError("Не удалось загрузить список заявок.", ex);
            }
        }

        private void LoadAddresses()
        {
            try
            {
                using (var context = new up01_8sem_2026Entities())
                {
                    var items = context.Addresses
                        .OrderBy(a => a.FullAddress)
                        .Select(a => new AddressView
                        {
                            FullAddress = a.FullAddress
                        })
                        .ToList();

                    _addresses = new ObservableCollection<AddressView>(items);
                    AddressesGrid.ItemsSource = _addresses;
                }
            }
            catch (Exception ex)
            {
                ShowError("Не удалось загрузить список адресов.", ex);
            }
        }

        private void LoadEmployees()
        {
            try
            {
                using (var context = new up01_8sem_2026Entities())
                {
                    var items = context.Employees
                        .OrderBy(e => e.FullName)
                        .Select(e => new EmployeeView
                        {
                            FullName = e.FullName,
                            Phone = e.Phone,
                            Position = e.Position,
                            ActiveLabel = e.IsActive ? "Да" : "Нет"
                        })
                        .ToList();

                    _employees = new ObservableCollection<EmployeeView>(items);
                    EmployeesGrid.ItemsSource = _employees;
                }
            }
            catch (Exception ex)
            {
                ShowError("Не удалось загрузить список сотрудников.", ex);
            }
        }

        private void LoadPartners()
        {
            try
            {
                using (var context = new up01_8sem_2026Entities())
                {
                    var items = context.People
                        .OrderBy(p => p.FullName)
                        .Select(p => new PartnerView
                        {
                            FullName = p.FullName,
                            Phone = p.Phone
                        })
                        .ToList();

                    _partners = new ObservableCollection<PartnerView>(items);
                    PartnersGrid.ItemsSource = _partners;
                }
            }
            catch (Exception ex)
            {
                ShowError("Не удалось загрузить список партнеров.", ex);
            }
        }

        private void AddRequestButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditor(null);
        }

        private void RequestsGrid_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var row = ItemsControl.ContainerFromElement(
                RequestsGrid,
                e.OriginalSource as DependencyObject) as DataGridRow;

            if (row == null)
            {
                return;
            }

            var selected = row.Item as ServiceRequestView;
            if (selected == null)
            {
                return;
            }

            OpenEditor(selected.ServiceRequestId);
        }

        private void DeleteRequestButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = RequestsGrid.SelectedItem as ServiceRequestView;
            if (selected == null)
            {
                MessageBox.Show(
                    "Выберите заявку для удаления.",
                    "Удаление",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                "Удалить выбранную заявку без возможности восстановления?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using (var context = new up01_8sem_2026Entities())
                {
                    var request = context.ServiceRequests
                        .Include(r => r.RequestHistory)
                        .FirstOrDefault(r => r.ServiceRequestId == selected.ServiceRequestId);

                    if (request == null)
                    {
                        MessageBox.Show(
                            "Заявка не найдена. Обновите список и попробуйте снова.",
                            "Удаление",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    context.RequestHistory.RemoveRange(request.RequestHistory);
                    context.ServiceRequests.Remove(request);
                    context.SaveChanges();
                }

                LoadRequests();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось удалить заявку.", ex);
            }
        }

        private void HistoryButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new RequestHistoryWindow();
            window.Owner = this;
            window.ShowDialog();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadAll();
        }

        private void OpenEditor(int? requestId)
        {
            var window = new RequestEditorWindow(requestId);
            window.Owner = this;
            window.ShowDialog();

            if (window.IsSaved)
            {
                LoadRequests();
            }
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
