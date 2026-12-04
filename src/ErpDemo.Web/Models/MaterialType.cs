using System.ComponentModel.DataAnnotations;

namespace ErpDemo.Web.Models;

public enum MaterialType
{
    [Display(Name = "Hammadde")] RawMaterial,
    [Display(Name = "Yarı Mamul")] SemiFinished,
    [Display(Name = "Mamul")] FinishedGood
}

