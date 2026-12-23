namespace PGK.UI
{
    /// <summary>Tells the player what the hero has got and why an order was refused.</summary>
    public class GameMessages : GameScreen
    {
        protected override void OnOpen()
        {
            Hero.Inventory.Added += ShowGain;
            Hero.Refused += ShowRefusal;
        }

        protected override void OnClose()
        {
            if (Hero == null)
                return;

            Hero.Inventory.Added -= ShowGain;
            Hero.Refused -= ShowRefusal;
        }

        private void ShowGain(ItemDefinition item, int amount) => Ui.Messages.ShowGain(item, amount);

        private void ShowRefusal(Refusal refusal) => Ui.Messages.ShowRefusal(refusal);
    }
}
