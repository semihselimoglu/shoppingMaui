using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AdminCampaignsViewModel : ObservableObject
{
    private readonly CampaignService _campaigns;
    private readonly NotificationService _notifications;
    private readonly ICatalogService _catalog;
    private readonly AuthService _auth;
    private bool _wasWide = true;
    private bool _hasMeasuredWidth;
    private int _editingId;
    private string _section = "discounts";
    private string _editorKind = "discount";
    private List<DiscountCampaign> _discounts = [];
    private List<HomeBanner> _banners = [];
    private List<BroadcastMessage> _broadcasts = [];

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    [ObservableProperty]
    public partial bool IsEditorOpen { get; set; }

    [ObservableProperty]
    public partial string EditorTitle { get; set; } = "Yeni indirim";

    [ObservableProperty]
    public partial string EditorError { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditPercentText { get; set; } = "10";

    [ObservableProperty]
    public partial string EditCouponCode { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditScopeLabel { get; set; } = "Tüm mağaza";

    [ObservableProperty]
    public partial DateTime EditStartDate { get; set; } = DateTime.Today;

    [ObservableProperty]
    public partial DateTime EditEndDate { get; set; } = DateTime.Today.AddDays(7);

    [ObservableProperty]
    public partial bool EditHasEndDate { get; set; } = true;

    [ObservableProperty]
    public partial bool EditIsActive { get; set; } = true;

    [ObservableProperty]
    public partial bool EditNotify { get; set; }

    [ObservableProperty]
    public partial string EditEyebrow { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditImageUrl { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditMessage { get; set; } = string.Empty;

    public double SidebarWidth => IsSidebarExpanded ? 260 : 72;
    public string SidebarToggleIcon => IsSidebarExpanded ? MaterialIcons.Menu : MaterialIcons.ChevronRight;
    public string Initials => _auth.Initials;
    public string AdminName => string.IsNullOrWhiteSpace(_auth.FullName) ? "Admin" : _auth.FullName;
    public bool HasEditorError => !string.IsNullOrWhiteSpace(EditorError);
    public bool IsDiscountSection => _section == "discounts";
    public bool IsBannerSection => _section == "banners";
    public bool IsBroadcastSection => _section == "broadcasts";
    public bool IsDiscountEditor => _editorKind == "discount";
    public bool IsBannerEditor => _editorKind == "banner";
    public bool IsBroadcastEditor => _editorKind == "broadcast";
    public bool IsCategoryScope => EditScopeLabel == "Kategoriler";
    public bool IsProductScope => EditScopeLabel == "Ürünler";
    public bool IsCouponScope => EditScopeLabel == "Kupon";
    public bool IsDiscountEmpty => VisibleDiscounts.Count == 0;
    public bool IsBannerEmpty => VisibleBanners.Count == 0;
    public bool IsBroadcastEmpty => VisibleBroadcasts.Count == 0;
    public bool HasEditImage => !string.IsNullOrWhiteSpace(EditImageUrl);
    public string AddButtonText => _section switch
    {
        "banners" => "Banner Ekle",
        "broadcasts" => "Bildirim Gönder",
        _ => "İndirim Ekle"
    };
    public string SaveButtonText => IsBroadcastEditor ? "Gönder" : "Kaydet";
    public string ActiveSummary => _section switch
    {
        "banners" => "Anasayfada tek aktif banner görünür. Diğerleri taslak kalır.",
        "broadcasts" => "Başlık ve metin tüm müşterilerin bildirimlerine gider.",
        _ => "Kapsama göre fiyat, rozet ve kampanya işareti güncellenir. Süre bitince eski fiyata döner."
    };
    public string ListFooter => _section switch
    {
        "banners" => $"{VisibleBanners.Count} banner",
        "broadcasts" => $"{VisibleBroadcasts.Count} gönderim",
        _ => $"{VisibleDiscounts.Count} indirim"
    };

    public ObservableCollection<DiscountCampaign> VisibleDiscounts { get; } = [];
    public ObservableCollection<HomeBanner> VisibleBanners { get; } = [];
    public ObservableCollection<BroadcastMessage> VisibleBroadcasts { get; } = [];
    public ObservableCollection<CampaignPickItem> CategoryPicks { get; } = [];
    public ObservableCollection<CampaignPickItem> ProductPicks { get; } = [];
    public ObservableCollection<string> ScopeOptions { get; } = ["Tüm mağaza", "Kategoriler", "Ürünler", "Kupon"];
    public ObservableCollection<AdminFilterChip> Sections { get; } = [];
    public ObservableCollection<AdminNavItem> NavItems { get; } = AdminNavigation.Items("campaigns");

    public AdminCampaignsViewModel(
        CampaignService campaigns,
        NotificationService notifications,
        ICatalogService catalog,
        AuthService auth)
    {
        _campaigns = campaigns;
        _notifications = notifications;
        _catalog = catalog;
        _auth = auth;
        Sections.Add(new AdminFilterChip { Key = "discounts", Title = "İndirimler", IsSelected = true });
        Sections.Add(new AdminFilterChip { Key = "banners", Title = "Banner" });
        Sections.Add(new AdminFilterChip { Key = "broadcasts", Title = "Bildirimler" });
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
        var data = await Task.Run(() => (
            Discounts: _campaigns.GetDiscounts().ToList(),
            Banners: _campaigns.GetBanners().ToList(),
            Broadcasts: _campaigns.GetBroadcasts().ToList()
        ));
        _discounts = data.Discounts;
        _banners = data.Banners;
        _broadcasts = data.Broadcasts;
        Refresh();
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    public void AdaptToWidth(double width)
    {
        if (width <= 0)
            return;

        var isWide = width >= 960;
        if (!_hasMeasuredWidth)
        {
            _hasMeasuredWidth = true;
            _wasWide = isWide;
            if (!isWide)
                IsSidebarExpanded = false;
            return;
        }

        if (_wasWide && !isWide)
            IsSidebarExpanded = false;

        _wasWide = isWide;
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
    private void SelectSection(AdminFilterChip? chip)
    {
        if (chip is null)
            return;

        _section = chip.Key;
        Refresh();
    }

    [RelayCommand]
    private void StartCreate()
    {
        _editingId = 0;
        EditorError = string.Empty;
        EditNotify = false;
        if (_section == "banners")
        {
            _editorKind = "banner";
            EditorTitle = "Yeni banner";
            EditEyebrow = "Sanal Market";
            EditTitle = string.Empty;
            EditImageUrl = string.Empty;
            EditIsActive = _banners.All(item => !item.IsActive);
        }
        else if (_section == "broadcasts")
        {
            _editorKind = "broadcast";
            EditorTitle = "Müşterilere bildir";
            EditTitle = string.Empty;
            EditMessage = string.Empty;
        }
        else
        {
            _editorKind = "discount";
            EditorTitle = "Yeni indirim";
            EditTitle = string.Empty;
            EditPercentText = "10";
            EditScopeLabel = "Tüm mağaza";
            EditCouponCode = string.Empty;
            EditStartDate = DateTime.Today;
            EditEndDate = DateTime.Today.AddDays(7);
            EditHasEndDate = true;
            EditIsActive = true;
            FillPicks([], []);
        }

        NotifyEditorKind();
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void StartEditDiscount(DiscountCampaign? campaign)
    {
        if (campaign is null)
            return;

        _editingId = campaign.Id;
        _editorKind = "discount";
        EditorTitle = "İndirimi düzenle";
        EditorError = string.Empty;
        EditTitle = campaign.Title;
        EditPercentText = campaign.Percent.ToString("0", CultureInfo.InvariantCulture);
        EditScopeLabel = campaign.Scope switch
        {
            DiscountScope.Categories => "Kategoriler",
            DiscountScope.Products => "Ürünler",
            DiscountScope.Coupon => "Kupon",
            _ => "Tüm mağaza"
        };
        EditCouponCode = campaign.CouponCode;
        EditStartDate = campaign.StartAt.Date;
        EditHasEndDate = campaign.EndAt is not null;
        EditEndDate = campaign.EndAt?.Date ?? DateTime.Today.AddDays(7);
        EditIsActive = campaign.IsActive;
        EditNotify = false;
        FillPicks(campaign.CategoryIds, campaign.ProductIds);
        NotifyEditorKind();
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void StartEditBanner(HomeBanner? banner)
    {
        if (banner is null)
            return;

        _editingId = banner.Id;
        _editorKind = "banner";
        EditorTitle = "Banner düzenle";
        EditorError = string.Empty;
        EditEyebrow = banner.Eyebrow;
        EditTitle = banner.Title;
        EditImageUrl = banner.ImageUrl;
        EditIsActive = banner.IsActive;
        NotifyEditorKind();
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void CloseEditor() => IsEditorOpen = false;

    [RelayCommand]
    private void TogglePick(CampaignPickItem? item)
    {
        if (item is null)
            return;

        item.IsPicked = !item.IsPicked;
    }

    [RelayCommand]
    private async Task Save()
    {
        EditorError = string.Empty;
        if (IsBroadcastEditor)
        {
            if (!_campaigns.TryAddBroadcast(EditTitle, EditMessage, out var error))
            {
                EditorError = error;
                return;
            }

            var count = _notifications.NotifyCustomers(EditTitle, EditMessage);
            IsEditorOpen = false;
            Reload();
            await Shell.Current.DisplayAlert("Gönderildi", $"{count} müşteriye bildirim iletildi.", "Tamam");
            return;
        }

        if (IsBannerEditor)
        {
            if (!_campaigns.TrySaveBanner(new HomeBanner
            {
                Id = _editingId,
                Eyebrow = EditEyebrow,
                Title = EditTitle,
                ImageUrl = EditImageUrl,
                IsActive = EditIsActive
            }, out var error))
            {
                EditorError = error;
                return;
            }

            IsEditorOpen = false;
            Reload();
            return;
        }

        if (!decimal.TryParse(EditPercentText.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var percent)
            && !decimal.TryParse(EditPercentText, NumberStyles.Number, new CultureInfo("tr-TR"), out percent))
        {
            EditorError = "Geçerli bir indirim oranı yazın.";
            return;
        }

        var scope = EditScopeLabel switch
        {
            "Kategoriler" => DiscountScope.Categories,
            "Ürünler" => DiscountScope.Products,
            "Kupon" => DiscountScope.Coupon,
            _ => DiscountScope.All
        };
        var categoryIds = CategoryPicks.Where(item => item.IsPicked).Select(item => int.Parse(item.Key)).ToList();
        var productIds = ProductPicks.Where(item => item.IsPicked).Select(item => item.Key).ToList();
        var draft = new DiscountCampaign
        {
            Id = _editingId,
            Title = EditTitle,
            Percent = percent,
            Scope = scope,
            CouponCode = EditCouponCode,
            StartAt = EditStartDate,
            EndAt = EditHasEndDate ? EditEndDate : null,
            IsActive = EditIsActive
        };

        if (!_campaigns.TrySaveDiscount(draft, categoryIds, productIds, out var discountError))
        {
            EditorError = discountError;
            return;
        }

        if (EditNotify)
        {
            _campaigns.TryAddBroadcast(EditTitle.Trim(), $"{EditTitle.Trim()}: %{percent:0} indirim başladı.", out _);
            _notifications.NotifyCustomers(EditTitle.Trim(), $"{EditTitle.Trim()}: %{percent:0} indirim başladı.");
        }

        IsEditorOpen = false;
        Reload();
    }

    [RelayCommand]
    private async Task DeleteDiscount(DiscountCampaign? campaign)
    {
        if (campaign is null)
            return;

        var confirmed = await Shell.Current.DisplayAlert(
            "İndirimi sil",
            $"{campaign.Title} silinsin mi? Uygulanan fiyatlar eski haline döner.",
            "Sil",
            "Vazgeç");
        if (!confirmed)
            return;

        _campaigns.DeleteDiscount(campaign.Id);
        if (_editingId == campaign.Id)
            IsEditorOpen = false;
        Reload();
    }

    [RelayCommand]
    private async Task DeleteBanner(HomeBanner? banner)
    {
        if (banner is null)
            return;

        var confirmed = await Shell.Current.DisplayAlert(
            "Banner sil",
            $"{banner.Title} silinsin mi?",
            "Sil",
            "Vazgeç");
        if (!confirmed)
            return;

        _campaigns.DeleteBanner(banner.Id);
        if (_editingId == banner.Id)
            IsEditorOpen = false;
        Reload();
    }

    [RelayCommand]
    private void ActivateBanner(HomeBanner? banner)
    {
        if (banner is null)
            return;

        _campaigns.ActivateBanner(banner.Id);
        Reload();
    }

    partial void OnSearchTextChanged(string value) => Refresh();
    [RelayCommand]
    private async Task PickImage()
    {
        var path = await LocalImagePicker.PickAsync();
        if (!string.IsNullOrWhiteSpace(path))
            EditImageUrl = path;
    }

    partial void OnEditorErrorChanged(string value) => OnPropertyChanged(nameof(HasEditorError));
    partial void OnEditImageUrlChanged(string value) => OnPropertyChanged(nameof(HasEditImage));
    partial void OnEditScopeLabelChanged(string value)
    {
        OnPropertyChanged(nameof(IsCategoryScope));
        OnPropertyChanged(nameof(IsProductScope));
        OnPropertyChanged(nameof(IsCouponScope));
    }

    partial void OnIsSidebarExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(SidebarWidth));
        OnPropertyChanged(nameof(SidebarToggleIcon));
    }

    private void FillPicks(IReadOnlyList<int> categoryIds, IReadOnlyList<string> productIds)
    {
        CategoryPicks.Clear();
        foreach (var category in _catalog.GetAllCategories())
        {
            CategoryPicks.Add(new CampaignPickItem
            {
                Key = category.Id.ToString(),
                Title = category.Name,
                IsPicked = categoryIds.Contains(category.Id)
            });
        }

        ProductPicks.Clear();
        foreach (var product in _catalog.GetAllProducts())
        {
            ProductPicks.Add(new CampaignPickItem
            {
                Key = product.Id,
                Title = product.Name,
                IsPicked = productIds.Contains(product.Id)
            });
        }
    }

    private void NotifyEditorKind()
    {
        OnPropertyChanged(nameof(IsDiscountEditor));
        OnPropertyChanged(nameof(IsBannerEditor));
        OnPropertyChanged(nameof(IsBroadcastEditor));
        OnPropertyChanged(nameof(IsCategoryScope));
        OnPropertyChanged(nameof(IsProductScope));
        OnPropertyChanged(nameof(IsCouponScope));
        OnPropertyChanged(nameof(SaveButtonText));
    }

    private void Refresh()
    {
        var query = SearchText.Trim();
        VisibleDiscounts.Clear();
        foreach (var item in _discounts.Where(item => Matches(item.Title, query)))
            VisibleDiscounts.Add(item);

        VisibleBanners.Clear();
        foreach (var item in _banners.Where(item => Matches(item.Title, query) || Matches(item.Eyebrow, query)))
            VisibleBanners.Add(item);

        VisibleBroadcasts.Clear();
        foreach (var item in _broadcasts.Where(item => Matches(item.Title, query) || Matches(item.Message, query)))
            VisibleBroadcasts.Add(item);

        foreach (var chip in Sections)
        {
            chip.IsSelected = chip.Key == _section;
            chip.Count = chip.Key switch
            {
                "banners" => _banners.Count,
                "broadcasts" => _broadcasts.Count,
                _ => _discounts.Count
            };
        }

        OnPropertyChanged(nameof(IsDiscountSection));
        OnPropertyChanged(nameof(IsBannerSection));
        OnPropertyChanged(nameof(IsBroadcastSection));
        OnPropertyChanged(nameof(IsDiscountEmpty));
        OnPropertyChanged(nameof(IsBannerEmpty));
        OnPropertyChanged(nameof(IsBroadcastEmpty));
        OnPropertyChanged(nameof(AddButtonText));
        OnPropertyChanged(nameof(ActiveSummary));
        OnPropertyChanged(nameof(ListFooter));
    }

    private static bool Matches(string value, string query) =>
        query.Length == 0 || value.Contains(query, StringComparison.CurrentCultureIgnoreCase);
}
