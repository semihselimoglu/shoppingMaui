using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AdminProductsViewModel : ObservableObject
{
    private readonly ICatalogService _catalog;
    private readonly AuthService _auth;
    private bool _wasWide = true;
    private bool _hasMeasuredWidth;
    private double _pageWidth;
    private bool _suppressActiveSave;
    private string? _editingId;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Category? SelectedCategoryFilter { get; set; }

    [ObservableProperty]
    public partial string SelectedStatus { get; set; } = "Tüm Durumlar";

    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    [ObservableProperty]
    public partial bool IsEditorOpen { get; set; }

    [ObservableProperty]
    public partial string EditorTitle { get; set; } = "Yeni Ürün";

    [ObservableProperty]
    public partial string EditName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditDescription { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditSku { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditImageUrl { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditPriceText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditOriginalPriceText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditStockText { get; set; } = "0";

    [ObservableProperty]
    public partial string EditUnit { get; set; } = "Adet";

    [ObservableProperty]
    public partial bool EditIsActive { get; set; } = true;

    [ObservableProperty]
    public partial bool EditExcludeFromMinCart { get; set; }

    [ObservableProperty]
    public partial Category? SelectedEditCategory { get; set; }

    public double SidebarWidth => IsSidebarExpanded ? 260 : 72;
    public string SidebarToggleIcon => IsSidebarExpanded ? MaterialIcons.Menu : MaterialIcons.ChevronRight;
    public string Initials => _auth.Initials;
    public string AdminName => string.IsNullOrWhiteSpace(_auth.FullName) ? "Admin" : _auth.FullName;
    public bool IsEmpty => VisibleProducts.Count == 0;
    public bool HasEditImage => !string.IsNullOrWhiteSpace(EditImageUrl);
    public string ActiveSummary => $"Toplam {_all.Count} ürün listeleniyor.";
    public string ListFooter => $"{VisibleProducts.Count} ürün gösteriliyor";
    public double TableWidth { get; private set; } = 900;

    public ObservableCollection<AdminProductRow> VisibleProducts { get; } = [];
    public ObservableCollection<Category> CategoryFilters { get; } = [];
    public ObservableCollection<Category> EditCategories { get; } = [];
    public ObservableCollection<string> StatusOptions { get; } = ["Tüm Durumlar", "Aktif", "Pasif", "Stokta Yok"];
    public ObservableCollection<string> UnitOptions { get; } = ["Adet", "Kg", "Litre"];
    public ObservableCollection<AdminNavItem> NavItems { get; } = AdminNavigation.Items("products");

    private List<Product> _all = [];

    public AdminProductsViewModel(ICatalogService catalog, AuthService auth)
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
        var products = await Task.Run(() => _catalog.GetAllProducts().ToList());
        var categories = await Task.Run(() => _catalog.GetCategories().ToList());
        _all = products;
        ApplyCategories(categories);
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
        _editingId = null;
        EditorTitle = "Yeni Ürün";
        EditName = string.Empty;
        EditDescription = string.Empty;
        EditSku = string.Empty;
        EditImageUrl = string.Empty;
        EditPriceText = string.Empty;
        EditOriginalPriceText = string.Empty;
        EditStockText = "0";
        EditUnit = "Adet";
        EditIsActive = true;
        EditExcludeFromMinCart = false;
        SelectedEditCategory = EditCategories.FirstOrDefault();
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void StartEdit(AdminProductRow? row)
    {
        if (row is null)
            return;

        _editingId = row.Id;
        EditorTitle = "Ürün Düzenle";
        EditName = row.Name;
        EditDescription = row.Description;
        EditSku = row.Sku;
        EditImageUrl = row.ImageUrl;
        EditPriceText = row.Price.ToString("0.00", CultureInfo.InvariantCulture);
        EditOriginalPriceText = row.OriginalPrice?.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty;
        EditStockText = row.Stock.ToString();
        EditUnit = UnitOptions.Contains(row.Unit) ? row.Unit : "Adet";
        EditIsActive = row.IsActive;
        EditExcludeFromMinCart = row.ExcludeFromMinCart;
        SelectedEditCategory = EditCategories.FirstOrDefault(item => item.Id == row.CategoryId)
            ?? EditCategories.FirstOrDefault();
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void CloseEditor() => IsEditorOpen = false;

    [RelayCommand]
    private async Task Save()
    {
        if (string.IsNullOrWhiteSpace(EditName))
        {
            await Shell.Current.DisplayAlert("Ürün", "Ürün adını yazın.", "Tamam");
            return;
        }

        if (!TryParseMoney(EditPriceText, out var price) || price <= 0)
        {
            await Shell.Current.DisplayAlert("Ürün", "Geçerli bir satış fiyatı yazın.", "Tamam");
            return;
        }

        decimal? original = null;
        if (!string.IsNullOrWhiteSpace(EditOriginalPriceText))
        {
            if (!TryParseMoney(EditOriginalPriceText, out var parsed) || parsed <= 0)
            {
                await Shell.Current.DisplayAlert("Ürün", "Geçerli bir eski fiyat yazın veya boş bırakın.", "Tamam");
                return;
            }

            original = parsed;
        }

        if (!int.TryParse(EditStockText.Trim(), out var stock) || stock < 0)
        {
            await Shell.Current.DisplayAlert("Ürün", "Stok sıfır veya daha büyük bir sayı olmalı.", "Tamam");
            return;
        }

        var sku = EditSku.Trim();
        if (sku.Length == 0)
            sku = $"MM-{DateTime.Now:HHmmss}";

        _catalog.SaveProduct(new Product
        {
            Id = _editingId ?? Guid.NewGuid().ToString("N")[..12],
            CategoryId = SelectedEditCategory?.Id is > 0 ? SelectedEditCategory.Id : null,
            Name = EditName.Trim(),
            Description = EditDescription.Trim(),
            Sku = sku,
            Unit = string.IsNullOrWhiteSpace(EditUnit) ? "Adet" : EditUnit,
            Price = price,
            OriginalPrice = original,
            ImageUrl = EditImageUrl.Trim(),
            Stock = stock,
            IsActive = stock <= 0 ? false : EditIsActive,
            ExcludeFromMinCart = EditExcludeFromMinCart
        });

        IsEditorOpen = false;
        Reload();
    }

    [RelayCommand]
    private async Task Delete(AdminProductRow? row)
    {
        if (row is null)
            return;

        var confirmed = await Shell.Current.DisplayAlert(
            "Ürünü Sil",
            $"{row.Name} silinsin mi?",
            "Sil",
            "Vazgeç");
        if (!confirmed)
            return;

        _catalog.DeleteProduct(row.Id);
        if (_editingId == row.Id)
            IsEditorOpen = false;
        Reload();
    }

    private void LoadCategories() => ApplyCategories(_catalog.GetCategories().ToList());

    private void ApplyCategories(IReadOnlyList<Category> categories)
    {
        var selectedFilterId = SelectedCategoryFilter?.Id ?? 0;
        var selectedEditId = SelectedEditCategory?.Id ?? 0;
        CategoryFilters.Clear();
        EditCategories.Clear();
        CategoryFilters.Add(new Category { Id = 0, Name = "Tüm Kategoriler" });
        EditCategories.Add(new Category { Id = 0, Name = "Kategori yok" });
        foreach (var category in categories)
        {
            CategoryFilters.Add(category);
            EditCategories.Add(category);
        }

        SelectedCategoryFilter = CategoryFilters.FirstOrDefault(item => item.Id == selectedFilterId)
            ?? CategoryFilters[0];
        SelectedEditCategory = EditCategories.FirstOrDefault(item => item.Id == selectedEditId)
            ?? EditCategories[0];
    }

    private void Refresh()
    {
        foreach (var row in VisibleProducts)
            row.PropertyChanged -= OnRowChanged;

        VisibleProducts.Clear();
        _suppressActiveSave = true;
        foreach (var product in _all.Where(Matches))
        {
            var row = AdminProductRow.From(product);
            row.PropertyChanged += OnRowChanged;
            VisibleProducts.Add(row);
        }

        _suppressActiveSave = false;
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(ActiveSummary));
        OnPropertyChanged(nameof(ListFooter));
    }

    private bool Matches(Product product)
    {
        if (SelectedCategoryFilter?.Id is > 0 && product.CategoryId != SelectedCategoryFilter.Id)
            return false;

        if (SelectedStatus == "Aktif" && !product.IsActive)
            return false;
        if (SelectedStatus == "Pasif" && product.IsActive)
            return false;
        if (SelectedStatus == "Stokta Yok" && product.Stock > 0)
            return false;

        var query = SearchText.Trim();
        if (query.Length == 0)
            return true;

        return product.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)
            || product.Sku.Contains(query, StringComparison.CurrentCultureIgnoreCase)
            || product.Unit.Contains(query, StringComparison.CurrentCultureIgnoreCase);
    }

    private void OnRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (_suppressActiveSave || sender is not AdminProductRow row)
            return;

        if (e.PropertyName == nameof(AdminProductRow.IsActive))
        {
            if (row.IsActive && row.Stock <= 0)
            {
                _suppressActiveSave = true;
                row.IsActive = false;
                _suppressActiveSave = false;
                _ = Shell.Current.DisplayAlert("Stok", "Stok 0 olan ürün açılamaz. Önce stok ekleyin.", "Tamam");
                return;
            }

            _catalog.SetProductActive(row.Id, row.IsActive);
            var match = _all.FirstOrDefault(item => item.Id == row.Id);
            if (match is not null)
            {
                var index = _all.IndexOf(match);
                _all[index] = new Product
                {
                    Id = match.Id,
                    CategoryId = match.CategoryId,
                    CategoryName = match.CategoryName,
                    Name = match.Name,
                    Description = match.Description,
                    Sku = match.Sku,
                    Unit = match.Unit,
                    Price = match.Price,
                    OriginalPrice = match.OriginalPrice,
                    ImageUrl = match.ImageUrl,
                    Badge = match.Badge,
                    IsDiscountBadge = match.IsDiscountBadge,
                    Stock = match.Stock,
                    IsActive = row.IsActive,
                    ExcludeFromMinCart = match.ExcludeFromMinCart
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
    partial void OnSelectedCategoryFilterChanged(Category? value) => Refresh();
    partial void OnSelectedStatusChanged(string value) => Refresh();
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

        var next = Math.Max(900, _pageWidth - SidebarWidth - 32);
        if (Math.Abs(next - TableWidth) < 0.5)
            return;

        TableWidth = next;
        OnPropertyChanged(nameof(TableWidth));
    }

    private static bool TryParseMoney(string value, out decimal amount)
    {
        var text = value.Trim().Replace(',', '.');
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
    }
}
