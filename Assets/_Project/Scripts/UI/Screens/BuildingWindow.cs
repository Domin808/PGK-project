using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Window of the building the hero stands at: its upgrade and the things he can craft there.
    /// Closes with ✕, with Esc and when the hero goes away.
    /// </summary>
    public class BuildingWindow : GameScreen
    {
        [SerializeField] private VisualTreeAsset layout;

        private readonly Dictionary<RecipeDefinition, ActionCard> recipeCards = new();

        private GamePanel window;
        private Label description;
        private ScrollView scroll;
        private VisualElement upgradePlace;
        private VisualElement highestLevel;
        private VisualElement recipeSection;
        private VisualElement recipePlace;

        private BuildingVisit visit; // Null while the window is closed.
        private BuildingLevel shownLevel;
        private ActionCard upgradeCard; // Null at the highest level.

        protected override void OnOpen()
        {
            layout.CloneTree(Ui.WindowArea);
            window = Ui.WindowArea.Q<GamePanel>("building-window");
            description = window.Q<Label>("description");
            scroll = window.Q<ScrollView>("scroll");
            upgradePlace = window.Q("upgrade-place");
            highestLevel = window.Q("highest-level");
            recipeSection = window.Q("recipe-section");
            recipePlace = window.Q("recipe-place");

            window.CloseClicked += Hide;
            Ui.CancelSteps.Set(CancelStep.Window, TryHide);

            Session.Buildings.Opened += Show;
            Session.Buildings.Changed += RefreshBuilding;
            Hero.Inventory.Changed += Refresh;
            Hero.ActivityChanged += FollowActivity;
            Hero.WorkStarted += FollowWork;

            Hide();
        }

        protected override void OnClose()
        {
            visit = null;
            if (Hero == null)
                return;

            Session.Buildings.Opened -= Show;
            Session.Buildings.Changed -= RefreshBuilding;
            Hero.Inventory.Changed -= Refresh;
            Hero.ActivityChanged -= FollowActivity;
            Hero.WorkStarted -= FollowWork;
        }

        private void Show(Building building)
        {
            IReadOnlyList<RecipeDefinition> recipes = Session.Catalog.RecipesFor(building.Definition);
            visit = new BuildingVisit(building, Hero, recipes);

            recipeCards.Clear();
            recipePlace.Clear();
            foreach (RecipeDefinition recipe in recipes)
                AddRecipe(recipe);

            SetVisible(recipeSection, recipes.Count > 0);
            ShowLevel();
            Refresh();

            scroll.scrollOffset = Vector2.zero;
            SetVisible(window, true);
        }

        private void Hide()
        {
            visit = null;
            SetVisible(window, false);
        }

        private bool TryHide()
        {
            bool wasOpen = visit != null;
            Hide();
            return wasOpen;
        }

        private void AddRecipe(RecipeDefinition recipe)
        {
            // A recipe without its own picture shows the item it makes.
            Sprite icon = recipe.Icon == null && !recipe.Result.IsBlank ? recipe.Result.Item.Icon : recipe.Icon;
            var card = new ActionCard(icon, recipe.DisplayName, recipe.Description, recipe.CraftSeconds, recipe.Cost, "Wytwórz")
            {
                name = recipe.Id
            };
            card.Clicked += () => visit.Craft(recipe);
            recipeCards.Add(recipe, card);
            recipePlace.Add(card);
        }

        /// <summary>The part that is different for every level: the name, the description and the next upgrade.</summary>
        private void ShowLevel()
        {
            Building building = visit.Building;
            shownLevel = building.CurrentLevel;
            window.Title = building.DisplayName;
            description.text = shownLevel != null ? shownLevel.Description : building.Definition.Description;

            BuildingLevel next = building.NextLevel;
            SetVisible(highestLevel, next == null);
            upgradePlace.Clear();
            upgradeCard = null;
            if (next == null)
                return;

            upgradeCard = new ActionCard(
                building.Definition.Icon, next.DisplayName, next.Description, next.BuildSeconds, next.Cost, "Ulepsz");
            upgradeCard.Clicked += () => visit.Upgrade();
            upgradePlace.Add(upgradeCard);
        }

        private void Refresh()
        {
            if (visit == null)
                return;

            if (visit.Building.CurrentLevel != shownLevel)
                ShowLevel();

            RefreshUpgrade();
            RecipeDefinition crafted = visit.CraftedRecipe;
            foreach ((RecipeDefinition recipe, ActionCard card) in recipeCards)
            {
                if (recipe == crafted)
                    card.ShowBusy("Wytwarzanie");
                else
                    card.Show(visit.CheckCraft(recipe), Hero.Inventory);
            }
        }

        private void RefreshUpgrade()
        {
            if (upgradeCard == null)
                return;

            if (visit.IsUnderConstruction)
            {
                upgradeCard.ShowBusy("Budowa");
                upgradeCard.Progress = visit.Building.Progress;
            }
            else
            {
                upgradeCard.Show(visit.CheckUpgrade(), Hero.Inventory);
            }
        }

        private void RefreshBuilding(Building building)
        {
            if (visit != null && visit.Building == building)
                Refresh();
        }

        private void FollowActivity(HeroActivity activity) => FollowHero();

        // Needed as well, because the activity stays the same when the hero passes from one craft to another.
        private void FollowWork()
        {
            visit?.NoteWorkStarted(Time.time);
            FollowHero();
        }

        private void FollowHero()
        {
            if (visit != null && visit.HasHeroLeft)
                Hide();
            else
                Refresh();
        }

        // Crafting is one long step without events on the way, so only its bar is moved in every frame.
        private void Update()
        {
            RecipeDefinition crafted = visit?.CraftedRecipe;
            if (crafted != null)
                recipeCards[crafted].Progress = visit.CraftProgress(Time.time);
        }

        private static void SetVisible(VisualElement element, bool isVisible)
        {
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
