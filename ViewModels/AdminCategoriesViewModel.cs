using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AdminCategoriesViewModel : ObservableObject
{
    private readonly ICatalogService _catalog;
    private readonly AuthService _auth;
    private bool _wasWide = true;
    private bool _hasMeasuredWidth;
    private double _pageWidth;
    private bool _suppressActiveSave;
    private int _editingId;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SelectedStatus { get; set; } = "Tüm Durumlar";

    [ObservableProperty]
    public partial string SelectedSort { get; set; } = "Sıralama: Manuel";

    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    [ObservableProperty]
    public partial bool IsEditorOpen { get; set; }

    [ObservableProperty]
    public partial string EditorTitle { get; set; } = "Yeni Kategori Ekle";

    [ObservableProperty]
    public partial string EditName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditIconKey { get; set; } = "category";

    [ObservableProperty]
    public partial bool EditIsActive { get; set; } = true;

    [ObservableProperty]
    public partial string EditImageUrl { get; set; } = string.Empty;

    public double SidebarWidth => IsSidebarExpanded ? 260 : 72;
    public string SidebarToggleIcon => IsSidebarExpanded ? MaterialIcons.Menu : MaterialIcons.ChevronRight;
    public string Initials => _auth.Initials;
    public string AdminName => string.IsNullOrWhiteSpace(_auth.FullName) ? "Admin" : _auth.FullName;
    public bool IsEmpty => VisibleCategories.Count == 0;
    public bool HasEditImage => !string.IsNullOrWhiteSpace(EditImageUrl);
    public string ActiveSummary => "Market içi ürün sınıflandırmalarını yönetin.";
    public string ListFooter => $"Toplam {VisibleCategories.Count} kategori";
    public double TableWidth { get; private set; } = 780;

    public ObservableCollection<AdminCategoryRow> VisibleCategories { get; } = [];
    public ObservableCollection<CategoryIconOption> IconOptions { get; } = [];
    public ObservableCollection<string> StatusOptions { get; } = ["Tüm Durumlar", "Aktif", "Pasif"];
    public ObservableCollection<string> SortOptions { get; } = ["Sıralama: Manuel", "Sıralama: A-Z", "Sıralama: Ürün Sayısı"];
    public ObservableCollection<AdminNavItem> NavItems { get; } = AdminNavigation.Items("categories");

    private List<Category> _all = [];

    public AdminCategoriesViewModel(ICatalogService catalog, AuthService auth)
    {
        _catalog = catalog;
        _auth = auth;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.FullName) or nameof(AuthService.IsLoggedIn) or null)
            {
                OnPropertyChanged(nameof(Initials));
                OnPropertyChanged(nameof(AdminName));
            }
        };
    }

    public void Reload() => _ = ReloadAsync();

    public async Task ReloadAsync()
    {
        _all = (await Task.Run(() => _catalog.GetAllCategories())).ToList();
        Refresh();
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    public void AdaptToWidth(double width)
    {
        if (width <= 0)
            return;

        _pageWidth = width;
        var isWide = width >= 960;
        if (!_hasMeasuredWidth)
        {
            _hasMeasuredWidth = true;
            _wasWide = isWide;
            if (!isWide)
                IsSidebarExpanded = false;
            UpdateTableWidth();
            return;
        }

        if (_wasWide && !isWide)
            IsSidebarExpanded = false;

        _wasWide = isWide;
        UpdateTableWidth();
    }

    [RelayCommand]
    private Task OpenNav(AdminNavItem? item)
    {
        if (item is null || item.IsActive)
            return Task.CompletedTask;

        return AdminNavigation.OpenAsync(item.Key);
    }

    [RelayCommand]
    private static Task ComingSoon(string? title) => AdminNavigation.ComingSoon(title);

    [RelayCommand]
    private async Task Logout()
    {
        var confirmed = await Shell.Current.DisplayAlert(
            "Çıkış Yap",
            "Yönetim panelinden çıkmak istiyor musunuz?",
            "Çıkış Yap",
            "Vazgeç");
        if (!confirmed)
            return;

        _auth.Logout();
        await Shell.Current.GoToAsync("//login");
    }

    [RelayCommand]
    private void StartCreate()
    {
        _editingId = 0;
        EditorTitle = "Yeni Kategori Ekle";
        EditName = string.Empty;
        EditIconKey = "category";
        EditImageUrl = string.Empty;
        EditIsActive = true;
        FillIcons();
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void StartEdit(AdminCategoryRow? row)
    {
        if (row is null)
            return;

        _editingId = row.Id;
        EditorTitle = "Kategori Düzenle";
        EditName = row.Name;
        EditIconKey = row.IconKey;
        EditImageUrl = row.ImageUrl;
        EditIsActive = row.IsActive;
        FillIcons();
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void CloseEditor() => IsEditorOpen = false;

    [RelayCommand]
    private void SelectIcon(CategoryIconOption? option)
    {
        if (option is null)
            return;

        EditIconKey = option.Key;
        foreach (var item in IconOptions)
            item.IsSelected = item.Key == option.Key;
    }

    [RelayCommand]
    private async Task Save()
    {
        if (string.IsNullOrWhiteSpace(EditName))
        {
            await Shell.Current.DisplayAlert("Kategori", "Kategori adını yazın.", "Tamam");
            return;
        }

        _catalog.SaveCategory(new Category
        {
            Id = _editingId,
            Name = EditName.Trim(),
            ImageUrl = EditImageUrl.Trim(),
            IconKey = EditIconKey,
            IsActive = EditIsActive
        });

        IsEditorOpen = false;
        Reload();
    }

    [RelayCommand]
    private async Task Delete(AdminCategoryRow? row)
    {
        if (row is null)
            return;

        var message = row.ProductCount > 0
            ? $"{row.Name} silinsin mi? {row.ProductCount} ürün kategorisiz kalacak."
            : $"{row.Name} silinsin mi?";
        var confirmed = await Shell.Current.DisplayAlert("Kategoriyi Sil", message, "Sil", "Vazgeç");
        if (!confirmed)
            return;

        _catalog.DeleteCategory(row.Id);
        if (_editingId == row.Id)
            IsEditorOpen = false;
        Reload();
    }

    [RelayCommand]
    private void MoveUp(AdminCategoryRow? row)
    {
        if (row is null || !row.CanMoveUp)
            return;

        _catalog.MoveCategory(row.Id, -1);
        Reload();
    }

    [RelayCommand]
    private void MoveDown(AdminCategoryRow? row)
    {
        if (row is null || !row.CanMoveDown)
            return;

        _catalog.MoveCategory(row.Id, 1);
        Reload();
    }

    private void FillIcons()
    {
        IconOptions.Clear();
        foreach (var option in CategoryIcons.Options(EditIconKey))
            IconOptions.Add(option);
    }

    private void Refresh()
    {
        foreach (var row in VisibleCategories)
            row.PropertyChanged -= OnRowChanged;

        VisibleCategories.Clear();
        _suppressActiveSave = true;

        IEnumerable<Category> query = _all.Where(Matches);
        query = SelectedSort switch
        {
            "Sıralama: A-Z" => query.OrderBy(item => item.Name),
            "Sıralama: Ürün Sayısı" => query.OrderByDescending(item => item.ProductCount).ThenBy(item => item.Name),
            _ => query.OrderBy(item => item.SortOrder).ThenBy(item => item.Name)
        };

        var list = query.Select(AdminCategoryRow.From).ToList();
        for (var i = 0; i < list.Count; i++)
        {
            list[i].CanMoveUp = SelectedSort.StartsWith("Sıralama: Manuel") && i > 0;
            list[i].CanMoveDown = SelectedSort.StartsWith("Sıralama: Manuel") && i < list.Count - 1;
            list[i].PropertyChanged += OnRowChanged;
            VisibleCategories.Add(list[i]);
        }

        _suppressActiveSave = false;
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(ListFooter));
    }

    private bool Matches(Category category)
    {
        if (SelectedStatus == "Aktif" && !category.IsActive)
            return false;
        if (SelectedStatus == "Pasif" && category.IsActive)
            return false;

        var query = SearchText.Trim();
        return query.Length == 0 || category.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase);
    }

    private void OnRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (_suppressActiveSave || sender is not AdminCategoryRow row)
            return;

        if (e.PropertyName == nameof(AdminCategoryRow.IsActive))
        {
            _catalog.SetCategoryActive(row.Id, row.IsActive);
            var match = _all.FirstOrDefault(item => item.Id == row.Id);
            if (match is not null)
            {
                var index = _all.IndexOf(match);
                _all[index] = new Category
                {
                    Id = match.Id,
                    Name = match.Name,
                    ImageUrl = match.ImageUrl,
                    IconKey = match.IconKey,
                    SortOrder = match.SortOrder,
                    ProductCount = match.ProductCount,
                    IsActive = row.IsActive
                };
            }
        }
    }

    [RelayCommand]
    private async Task PickImage()
    {
        var path = await LocalImagePicker.PickAsync();
        if (!string.IsNullOrWhiteSpace(path))
            EditImageUrl = path;
    }

    partial void OnSearchTextChanged(string value) => Refresh();
    partial void OnSelectedStatusChanged(string value) => Refresh();
    partial void OnSelectedSortChanged(string value) => Refresh();
    partial void OnEditImageUrlChanged(string value) => OnPropertyChanged(nameof(HasEditImage));

    partial void OnIsSidebarExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(SidebarWidth));
        OnPropertyChanged(nameof(SidebarToggleIcon));
        UpdateTableWidth();
    }

    private void UpdateTableWidth()
    {
        if (_pageWidth <= 0)
            return;

        var next = Math.Max(780, _pageWidth - SidebarWidth - 32);
        if (Math.Abs(next - TableWidth) < 0.5)
            return;

        TableWidth = next;
        OnPropertyChanged(nameof(TableWidth));
    }
}
