using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using SihyuPOSPayroll.Models;
using SihyuPOSPayroll.Helpers;

namespace SihyuPOSPayroll.ViewModels
{
    public class PayrollViewModel : INotifyPropertyChanged
    {
        // ── Backing store ─────────────────────────────────────────────────────
        private readonly List<PayrollModel> _allPayrolls = new();

        // ── Exposed to DataGrid ───────────────────────────────────────────────
        public ObservableCollection<PayrollModel> PayrollList { get; } = new();

        // ── DB delete delegate ────────────────────────────────────────────────
        private readonly Func<int, bool>? _deleteById;

        // ── Commands ──────────────────────────────────────────────────────────
        public ICommand DeleteCommand        { get; }
        public ICommand DeleteSelectedCommand { get; }
        public ICommand SelectAllCommand     { get; }

        // ── Selection state ───────────────────────────────────────────────────
        private bool _isAllSelected;
        public bool IsAllSelected
        {
            get => _isAllSelected;
            set
            {
                if (_isAllSelected == value) return;
                _isAllSelected = value;
                OnPropertyChanged(nameof(IsAllSelected));
                // Propagate to every visible row
                foreach (var p in PayrollList)
                    p.IsSelected = value;
                RefreshSelectionState();
            }
        }

        private int _selectedCount;
        public int SelectedCount
        {
            get => _selectedCount;
            set { if (_selectedCount != value) { _selectedCount = value; OnPropertyChanged(nameof(SelectedCount)); OnPropertyChanged(nameof(HasSelection)); } }
        }

        public bool HasSelection => _selectedCount > 0;

        // ── Constructors ──────────────────────────────────────────────────────
        public PayrollViewModel() : this(deleteById: null) { }

        public PayrollViewModel(Func<int, bool>? deleteById)
        {
            _deleteById = deleteById;
            DeleteCommand         = new RelayCommand<PayrollModel>(DeleteSingle, p => p != null);
            DeleteSelectedCommand = new RelayCommand<object>(_ => DeleteSelected(), _ => HasSelection);
            SelectAllCommand      = new RelayCommand<object>(_ => ToggleSelectAll());
        }

        // ── Load / filter ─────────────────────────────────────────────────────
        public void LoadPayrolls(List<PayrollModel> payrolls)
        {
            // Unsubscribe old items
            foreach (var p in _allPayrolls) p.PropertyChanged -= Row_PropertyChanged;

            _allPayrolls.Clear();
            if (payrolls != null)
            {
                foreach (var p in payrolls)
                {
                    p.IsSelected = false;
                    p.PropertyChanged += Row_PropertyChanged;
                    _allPayrolls.Add(p);
                }
            }

            RebuildList(_allPayrolls);
            RefreshSelectionState();
        }

        public void FilterPayroll(string? filter)
        {
            var needle = (filter ?? string.Empty).Trim().ToLowerInvariant();
            var source = string.IsNullOrEmpty(needle)
                ? _allPayrolls
                : _allPayrolls.Where(p =>
                    p.EmployeeId.ToString().Contains(needle) ||
                    (!string.IsNullOrWhiteSpace(p.EmployeeFullName) && p.EmployeeFullName!.ToLowerInvariant().Contains(needle)) ||
                    (!string.IsNullOrWhiteSpace(p.BranchName)       && p.BranchName!.ToLowerInvariant().Contains(needle))       ||
                    (!string.IsNullOrWhiteSpace(p.ShiftType)         && p.ShiftType!.ToLowerInvariant().Contains(needle))        ||
                    p.StartDate.ToString("yyyy-MM-dd").Contains(needle) ||
                    p.EndDate.ToString("yyyy-MM-dd").Contains(needle));

            RebuildList(source);
            RefreshSelectionState();
        }

        // ── Single-row delete ─────────────────────────────────────────────────
        private void DeleteSingle(PayrollModel? payroll)
        {
            if (payroll == null) return;

            var confirm = MessageBox.Show(
                $"Delete payroll record for employee #{payroll.EmployeeId}?\nThis cannot be undone.",
                "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;

            if (!TryDeleteFromDb(payroll.Id)) return;

            payroll.PropertyChanged -= Row_PropertyChanged;
            _allPayrolls.Remove(payroll);
            PayrollList.Remove(payroll);
            RefreshSelectionState();
        }

        // ── Bulk delete (all checked rows) ────────────────────────────────────
        public void DeleteSelected()
        {
            var targets = PayrollList.Where(p => p.IsSelected).ToList();
            if (targets.Count == 0) return;

            var confirm = MessageBox.Show(
                $"Delete {targets.Count} selected payroll record{(targets.Count > 1 ? "s" : "")}?\nThis cannot be undone.",
                "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;

            var failed = 0;
            foreach (var p in targets)
            {
                if (!TryDeleteFromDb(p.Id)) { failed++; continue; }
                p.PropertyChanged -= Row_PropertyChanged;
                _allPayrolls.Remove(p);
                PayrollList.Remove(p);
            }

            if (failed > 0)
                MessageBox.Show($"{failed} record(s) could not be deleted.", "Partial Failure",
                    MessageBoxButton.OK, MessageBoxImage.Warning);

            RefreshSelectionState();
        }

        // ── Select-all toggle ─────────────────────────────────────────────────
        private void ToggleSelectAll()
        {
            bool newState = !PayrollList.All(p => p.IsSelected);
            foreach (var p in PayrollList) p.IsSelected = newState;
            _isAllSelected = newState;
            OnPropertyChanged(nameof(IsAllSelected));
            RefreshSelectionState();
        }

        // ── Row checkbox changed ──────────────────────────────────────────────
        private void Row_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PayrollModel.IsSelected))
                RefreshSelectionState();
        }

        private void RefreshSelectionState()
        {
            SelectedCount = PayrollList.Count(p => p.IsSelected);

            bool allChecked = PayrollList.Count > 0 && PayrollList.All(p => p.IsSelected);
            if (_isAllSelected != allChecked)
            {
                _isAllSelected = allChecked;
                OnPropertyChanged(nameof(IsAllSelected));
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        private bool TryDeleteFromDb(int id)
        {
            if (_deleteById == null) return true; // UI-only mode
            try
            {
                var ok = _deleteById(id);
                if (!ok)
                    MessageBox.Show($"Failed to delete record #{id}.", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                return ok;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deleting record #{id}.\n\n{ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void RebuildList(IEnumerable<PayrollModel> source)
        {
            PayrollList.Clear();
            foreach (var p in source) PayrollList.Add(p);
            OnPropertyChanged(nameof(PayrollList));
        }

        // ── INotifyPropertyChanged ────────────────────────────────────────────
        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
