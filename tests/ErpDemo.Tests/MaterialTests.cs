using System.ComponentModel.DataAnnotations;
using System.Globalization;
using ErpDemo.Web.Models;

namespace ErpDemo.Tests;

public class MaterialTests
{
    [Theory]
    [InlineData(4, 5, true)]
    [InlineData(5, 5, true)]
    [InlineData(6, 5, false)]
    public void CriticalStockIncludesTheThreshold(decimal stock, decimal critical, bool expected)
    {
        var material = new Material { StockQuantity = stock, CriticalStockLevel = critical };
        Assert.Equal(expected, material.IsBelowCritical);
    }

    [Fact]
    public void EnumDisplayNameIsTurkish()
    {
        Assert.Equal("Hammadde", MaterialType.RawMaterial.GetDisplayName());
        Assert.Equal("Yarı Mamul", MaterialType.SemiFinished.GetDisplayName());
        Assert.Equal("m²", UnitOfMeasure.SquareMeter.GetDisplayName());
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void NegativeQuantitiesAreRejected(decimal stock, decimal critical)
    {
        var material = new Material
        {
            Code = "HM-001", Name = "Meşe kereste",
            StockQuantity = stock, CriticalStockLevel = critical
        };
        Assert.False(Validator.TryValidateObject(material, new ValidationContext(material), [], true));
    }

    [Fact]
    public void UndefinedEnumsAreRejected()
    {
        var material = new Material { Code = "X", Name = "Malzeme", Type = (MaterialType)99 };
        Assert.False(Validator.TryValidateObject(material, new ValidationContext(material), [], true));
    }

    [Fact]
    public void DecimalValidationWorksUnderTurkishCulture()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            var material = new Material
            {
                Code = "HM-001", Name = "Meşe kereste",
                StockQuantity = 12.345m, CriticalStockLevel = 1.25m
            };
            Assert.True(Validator.TryValidateObject(material, new ValidationContext(material), [], true));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }
}

