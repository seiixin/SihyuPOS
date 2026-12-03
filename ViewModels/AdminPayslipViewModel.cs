using SihyuPOSPayroll.Models;
using SihyuPOSPayroll.Services;
using SihyuPOSPayroll.Helpers;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using System.Windows;
using System.Threading.Tasks;
using System.Threading;

namespace SihyuPOSPayroll.ViewModels
{
    public class AdminPayslipViewModel : BaseViewModel
    {
        private ObservableCollection<PayslipRequestModel> _allRequests = new();
        private ObservableCollection<PayslipRequestModel> _payslipRequests = new();
        private readonly PayslipService _payslipService;
        private readonly SemaphoreSlim _loadGate = new(1, 1);
        private bool _isLoading;
        private string _statusMessage = string.Empty;
        private string _searchText = string.Empty;
        private string _statusFilter = "All";
        private bool _sortDescending = true;

        public ObservableCollection<PayslipRequestModel> PayslipRequests
        {
            get => _payslipRequests;
            set => SetProperty(ref _payslipRequests, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    FilterPayslipRequests(value);
                }
            }
        }

        public ICommand ApproveCommand { get; }
        public ICommand DenyCommand { get; }
        public ICommand DoneCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ReopenCommand { get; }
        public ICommand RefreshCommand { get; }

        public int TotalRequests => _allRequests.Count;
        public int PendingRequests => _allRequests.Count(r => string.Equals(r.Status, "Pending", StringComparison.OrdinalIgnoreCase));
        public int ApprovedRequests => _allRequests.Count(r => string.Equals(r.Status, "Approved", StringComparison.OrdinalIgnoreCase));
        public int DoneRequests => _allRequests.Count(r => string.Equals(r.Status, "Done", StringComparison.OrdinalIgnoreCase));
        public string StatusFilter
        {
            get => _statusFilter;
            private set => SetProperty(ref _statusFilter, value);
        }
        public bool SortDescending
        {
            get => _sortDescending;
            private set => SetProperty(ref _sortDescending, value);
        }
        public string SortLabel => SortDescending ? "Date: Newest" : "Date: Oldest";

        public AdminPayslipViewModel()
        {
            _payslipService = new PayslipService();

            ApproveCommand = new RelayCommand<PayslipRequestModel>(async (request) => await ApproveRequestAsync(request), CanExecuteStatusCommand);
            DenyCommand = new RelayCommand<PayslipRequestModel>(async (request) => await DenyRequestAsync(request), CanExecuteStatusCommand);
            DoneCommand = new RelayCommand<PayslipRequestModel>(async (request) => await MarkRequestDoneAsync(request), CanExecuteStatusCommand);
            DeleteCommand = new RelayCommand<PayslipRequestModel>(async (request) => await DeleteRequestAsync(request), CanDeleteRequest);
            ReopenCommand = new RelayCommand<PayslipRequestModel>(async (request) => await ReopenRequestAsync(request), CanExecuteStatusCommand);
            RefreshCommand = new RelayCommand(async _ => await LoadPayslipRequestsFromDatabaseAsync());
        }

        public async Task LoadPayslipRequestsFromDatabaseAsync()
        {
            if (!await _loadGate.WaitAsync(0))
                return;

            try
            {
                IsLoading = true;
                StatusMessage = "Loading payslip requests...";

                // Keep SQLite work off the UI thread, then update the bound collections
                // after await resumes on WPF's UI synchronization context.
                var data = await Task.Run(() => _payslipService.GetAllPayslipRequests());
                _allRequests = new ObservableCollection<PayslipRequestModel>(data);
                ApplyFilters();

                StatusMessage = $"Loaded {PayslipRequests.Count} payslip requests";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading data: {ex.Message}";
                ShowErrorMessage($"Failed to load payslip requests: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                _loadGate.Release();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        // Non-async version for compatibility
        public async void LoadPayslipRequestsFromDatabase()
        {
            await LoadPayslipRequestsFromDatabaseAsync();
        }

        public void FilterPayslipRequests(string filterText)
        {
            ApplyFilters();
        }

        public void SetStatusFilter(string filter)
        {
            StatusFilter = string.IsNullOrWhiteSpace(filter) ? "All" : filter;
            ApplyFilters();
        }

        public void ToggleSort()
        {
            SortDescending = !SortDescending;
            OnPropertyChanged(nameof(SortLabel));
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            var query = _allRequests.AsEnumerable();
            if (!string.Equals(StatusFilter, "All", StringComparison.OrdinalIgnoreCase))
                query = query.Where(p => string.Equals(p.Status, StatusFilter, StringComparison.OrdinalIgnoreCase));

            var term = SearchText?.Trim() ?? string.Empty;
            if (term.Length > 0)
            {
                query = query.Where(p => p.EmployeeId.ToString().Contains(term, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrWhiteSpace(p.FullName) && p.FullName.Contains(term, StringComparison.OrdinalIgnoreCase))
                    || (!string.IsNullOrWhiteSpace(p.Status) && p.Status.Contains(term, StringComparison.OrdinalIgnoreCase)));
            }

            query = SortDescending
                ? query.OrderByDescending(p => p.RequestDate)
                : query.OrderBy(p => p.RequestDate);
            PayslipRequests = new ObservableCollection<PayslipRequestModel>(query);
            StatusMessage = PayslipRequests.Count == _allRequests.Count
                ? $"Total Requests: {_allRequests.Count}"
                : $"Showing {PayslipRequests.Count} of {_allRequests.Count} requests";
            OnPropertyChanged(nameof(TotalRequests));
            OnPropertyChanged(nameof(PendingRequests));
            OnPropertyChanged(nameof(ApprovedRequests));
            OnPropertyChanged(nameof(DoneRequests));
        }

        private bool CanExecuteStatusCommand(PayslipRequestModel request)
        {
            return request != null && !IsLoading;
        }

        private bool CanDeleteRequest(PayslipRequestModel request)
        {
            return request != null && !IsLoading &&
                   (string.Equals(request.Status, "Denied", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(request.Status, "Done", StringComparison.OrdinalIgnoreCase));
        }

        private async Task ApproveRequestAsync(PayslipRequestModel request)
        {
            if (request == null) return;

            try
            {
                if (string.Equals(request.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                {
                    ShowInfoMessage("Request is already approved.");
                    return;
                }

                var result = MessageBox.Show(
                    $"Are you sure you want to approve the payslip request for {request.FullName}?",
                    "Confirm Approval",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    IsLoading = true;
                    StatusMessage = "Approving request...";

                    await Task.Run(() =>
                    {
                        var success = _payslipService.UpdateRequestStatus(request.Id, "Approved");

                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            if (success)
                            {
                                request.Status = "Approved";
                                ApplyFilters();
                                StatusMessage = $"Request for {request.FullName} has been approved";
                            }
                            else
                            {
                                StatusMessage = "Failed to approve request";
                                ShowErrorMessage("Failed to approve the request. Please try again.");
                            }
                        });
                    });
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                ShowErrorMessage($"Error approving request: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task DenyRequestAsync(PayslipRequestModel request)
        {
            if (request == null) return;

            try
            {
                if (string.Equals(request.Status, "Denied", StringComparison.OrdinalIgnoreCase))
                {
                    ShowInfoMessage("Request is already denied.");
                    return;
                }

                var result = MessageBox.Show(
                    $"Are you sure you want to deny the payslip request for {request.FullName}?",
                    "Confirm Denial",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    IsLoading = true;
                    StatusMessage = "Denying request...";

                    await Task.Run(() =>
                    {
                        var success = _payslipService.UpdateRequestStatus(request.Id, "Denied");

                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            if (success)
                            {
                                request.Status = "Denied";
                                ApplyFilters();
                                StatusMessage = $"Request for {request.FullName} has been denied";
                            }
                            else
                            {
                                StatusMessage = "Failed to deny request";
                                ShowErrorMessage("Failed to deny the request. Please try again.");
                            }
                        });
                    });
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                ShowErrorMessage($"Error denying request: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task MarkRequestDoneAsync(PayslipRequestModel request)
        {
            if (request == null) return;

            try
            {
                if (string.Equals(request.Status, "Done", StringComparison.OrdinalIgnoreCase))
                {
                    ShowInfoMessage("Request is already marked as done.");
                    return;
                }

                if (!string.Equals(request.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                {
                    ShowInfoMessage("Only approved requests can be marked as done.");
                    return;
                }

                var result = MessageBox.Show(
                    $"Are you sure you want to mark the payslip request for {request.FullName} as done?",
                    "Confirm Done",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    IsLoading = true;
                    StatusMessage = "Marking request as done...";

                    await Task.Run(() =>
                    {
                        var success = _payslipService.UpdateRequestStatus(request.Id, "Done");

                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            if (success)
                            {
                                request.Status = "Done";
                                ApplyFilters();
                                StatusMessage = $"Request for {request.FullName} has been marked as done";
                            }
                            else
                            {
                                StatusMessage = "Failed to mark request as done";
                                ShowErrorMessage("Failed to mark the request as done. Please try again.");
                            }
                        });
                    });
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                ShowErrorMessage($"Error marking request as done: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task DeleteRequestAsync(PayslipRequestModel request)
        {
            if (request == null) return;

            try
            {
                var result = MessageBox.Show(
                    $"Are you sure you want to delete the payslip request for {request.FullName}?\n\nThis action cannot be undone.",
                    "Confirm Delete",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    IsLoading = true;
                    StatusMessage = "Deleting request...";

                    await Task.Run(() =>
                    {
                        var success = _payslipService.DeletePayslipRequest(request.Id);

                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            if (success)
                            {
                                _allRequests.Remove(request);
                                PayslipRequests.Remove(request);
                                StatusMessage = $"Request for {request.FullName} has been deleted";
                            }
                            else
                            {
                                StatusMessage = "Failed to delete request";
                                ShowErrorMessage("Failed to delete the request. Please try again.");
                            }
                        });
                    });
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                ShowErrorMessage($"Error deleting request: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task ReopenRequestAsync(PayslipRequestModel request)
        {
            if (request == null) return;
            try
            {
                IsLoading = true;
                StatusMessage = "Re-opening request...";
                var success = await Task.Run(() => _payslipService.UpdateRequestStatus(request.Id, "Pending"));
                if (success)
                {
                    request.Status = "Pending";
                    ApplyFilters();
                    StatusMessage = $"Request for {request.FullName} is pending review";
                }
                else
                {
                    ShowErrorMessage("Failed to re-open the request. Please try again.");
                }
            }
            catch (Exception ex)
            {
                ShowErrorMessage($"Error re-opening request: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private static void ShowErrorMessage(string message)
        {
            MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private static void ShowInfoMessage(string message)
        {
            MessageBox.Show(message, "Information", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
