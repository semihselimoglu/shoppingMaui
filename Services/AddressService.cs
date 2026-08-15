using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public partial class AddressService : ObservableObject
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly AuthService _auth;

    public ObservableCollection<DeliveryAddress> Addresses { get; } = [];

    [ObservableProperty]
    public partial DeliveryAddress? Selected { get; set; }

    public AddressService(IDbContextFactory<AppDbContext> dbFactory, AuthService auth)
    {
        _dbFactory = dbFactory;
        _auth = auth;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.UserId) or null)
                Load();
        };
        Load();
    }

    public DeliveryAddress? Find(string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? null
            : Addresses.FirstOrDefault(item => item.Id == id);

    public DeliveryAddress Upsert(string? id, string title, string detail, bool isDefault)
    {
        if (_auth.UserId is not int userId)
            throw new InvalidOperationException("Giriş yapılmadan adres kaydedilemez.");

        using var db = _dbFactory.CreateDbContext();
        AddressEntity entity;
        if (int.TryParse(id, out var existingId))
        {
            entity = db.Addresses.First(item => item.Id == existingId && item.UserId == userId);
        }
        else
        {
            entity = new AddressEntity { UserId = userId };
            db.Addresses.Add(entity);
        }

        entity.Title = title.Trim();
        entity.Detail = detail.Trim();

        var otherCount = db.Addresses.Count(item => item.UserId == userId && item.Id != entity.Id);
        var makeDefault = isDefault || otherCount == 0;
        if (makeDefault)
        {
            foreach (var item in db.Addresses.Where(item => item.UserId == userId))
                item.IsDefault = false;
            entity.IsDefault = true;
        }

        db.SaveChanges();
        Load();
        var mapped = Find(entity.Id.ToString());
        if (mapped is not null)
            Select(mapped);
        return mapped ?? throw new InvalidOperationException("Adres kaydedilemedi.");
    }

    public void Select(DeliveryAddress? address)
    {
        Selected = address;
        foreach (var item in Addresses)
            item.IsSelected = item.Id == address?.Id;

        if (int.TryParse(address?.Id, out var addressId))
            _auth.SetSelectedAddressId(addressId);
        else
            _auth.SetSelectedAddressId(null);

        Notify();
    }

    public void SetDefault(DeliveryAddress address)
    {
        if (_auth.UserId is not int userId || !int.TryParse(address.Id, out var addressId))
            return;

        using var db = _dbFactory.CreateDbContext();
        foreach (var item in db.Addresses.Where(item => item.UserId == userId))
            item.IsDefault = item.Id == addressId;
        db.SaveChanges();
        Load();
    }

    public void Delete(DeliveryAddress address)
    {
        if (_auth.UserId is not int userId || !int.TryParse(address.Id, out var addressId))
            return;

        using var db = _dbFactory.CreateDbContext();
        var entity = db.Addresses.FirstOrDefault(item => item.Id == addressId && item.UserId == userId);
        if (entity is null)
            return;

        db.Addresses.Remove(entity);
        db.SaveChanges();

        if (!db.Addresses.Any(item => item.UserId == userId && item.IsDefault))
        {
            var first = db.Addresses.FirstOrDefault(item => item.UserId == userId);
            if (first is not null)
            {
                first.IsDefault = true;
                db.SaveChanges();
            }
        }

        Load();
    }

    private void Load()
    {
        Addresses.Clear();
        Selected = null;

        if (_auth.UserId is not int userId)
        {
            Notify();
            return;
        }

        using var db = _dbFactory.CreateDbContext();
        var user = db.Users.AsNoTracking().FirstOrDefault(item => item.Id == userId);
        var rows = db.Addresses
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.IsDefault)
            .ThenBy(item => item.Id)
            .ToList();

        foreach (var row in rows)
        {
            Addresses.Add(new DeliveryAddress
            {
                Id = row.Id.ToString(),
                Title = row.Title,
                Detail = row.Detail,
                IsDefault = row.IsDefault
            });
        }

        var selected = Addresses.FirstOrDefault(item => item.Id == user?.SelectedAddressId?.ToString())
            ?? Addresses.FirstOrDefault(item => item.IsDefault)
            ?? Addresses.FirstOrDefault();

        if (selected is not null)
        {
            Selected = selected;
            foreach (var item in Addresses)
                item.IsSelected = item.Id == selected.Id;
        }

        Notify();
    }

    private void Notify() => OnPropertyChanged(nameof(Selected));
}
