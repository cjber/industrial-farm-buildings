using System.Linq;
using IndustrialFarmBuildings.Core;
using Xunit;

namespace IndustrialFarmBuildings.Tests;

public class LocalizationTests
{
    [Fact]
    public void RussianFactoryCountFollowsTheUninflectedItemName()
    {
        var translations = TestTranslations.Load("ru.json");
        Assert.Equal("Уголь: 28", translations.Get("factory.info.item", new { count = 28, name = "Уголь" }));
    }

    [Fact]
    public void EveryBuildingHasNameAndDescriptionText()
    {
        TestTranslations translations = TestTranslations.Default;
        foreach (BuildingSpec spec in BuildingCatalog.All)
        {
            string nameKey = ModText.BuildingNameKey(spec);
            string descriptionKey = ModText.BuildingDescriptionKey(spec);
            Assert.True(translations.Has(nameKey), nameKey);
            Assert.True(translations.Has(descriptionKey), descriptionKey);
            Assert.NotEqual(nameKey, translations.Get(nameKey));
            Assert.NotEqual(descriptionKey, translations.Get(descriptionKey));
        }
    }

    [Fact]
    public void EveryMaterialIdMapsToTranslatedText()
    {
        TestTranslations translations = TestTranslations.Default;
        foreach (Material material in BuildingCatalog.All.SelectMany(s => s.Materials))
        {
            string key = ModText.MaterialNameKey(material.ItemId);
            Assert.NotEqual("material.unknown", key);
            Assert.True(translations.Has(key), key);
            Assert.NotEqual(key, translations.Get(key));
        }
        Assert.True(translations.Has(ModText.MaterialNameKey("(O)0")));
    }

    [Fact]
    public void ConsoleLineMatchesTheDocumentedEnglishText()
    {
        TestTranslations translations = TestTranslations.Default;
        BuildingPlan warehouse = BuildingCatalog.Plan(new ModConfig()).Single(p => p.Spec.Key == "Warehouse");
        Assert.Equal(
            "Warehouse (7x4): built by Robin, 15000g, 350 Wood, 150 Stone, 10 Iron Bar.",
            ModText.Describe(warehouse, translations.Get));
    }

    [Fact]
    public void ConsoleLineFollowsTranslatedNamesStatesAndMaterials()
    {
        TestTranslations translations = TestTranslations.Default.With(
            ("building.warehouse.name", "Entrepot"),
            ("material.wood", "Bois"),
            ("command.state.built_by", "construit par {{builder}}"));
        BuildingPlan warehouse = BuildingCatalog.Plan(new ModConfig()).Single(p => p.Spec.Key == "Warehouse");

        Assert.Equal(
            "Entrepot (7x4): construit par Robin, 15000g, 350 Bois, 150 Stone, 10 Iron Bar.",
            ModText.Describe(warehouse, translations.Get));
    }

    [Fact]
    public void ConsoleLineUsesTranslatedSwitchedOffAndNoMaterialsText()
    {
        TestTranslations translations = TestTranslations.Default.With(
            ("building.smokestack.name", "Cheminee"),
            ("command.state.switched_off", "desactive"),
            ("command.materials.none", "sans materiaux"));
        var config = new ModConfig
        {
            RequireMaterials = false,
            Buildings = new System.Collections.Generic.Dictionary<string, bool> { ["Smokestack"] = false },
        };
        BuildingPlan smokestack = BuildingCatalog.Plan(config).Single(p => p.Spec.Key == "Smokestack");

        Assert.Equal("Cheminee (2x2): desactive, 4000g, sans materiaux.", ModText.Describe(smokestack, translations.Get));
    }

    [Fact]
    public void MissingTranslationFallsBackToKeySoGapsAreVisible()
    {
        TestTranslations translations = TestTranslations.Default.With(("building.factory.name", ""));
        Assert.Equal("", translations.Get("building.factory.name"));
        Assert.Equal("no.such.key", translations.Get("no.such.key"));
    }
}
