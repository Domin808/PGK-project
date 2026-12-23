using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PGK.UI;

namespace PGK.Tests
{
    public class HudTests
    {
        private MessageQueue queue;

        [SetUp]
        public void SetUp() => queue = new MessageQueue();

        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void EveryRefusalReasonHasItsOwnText()
        {
            string textOfUnknownReason = RefusalText.For(new Refusal((RefusalReason)int.MaxValue));
            var texts = new HashSet<string> { textOfUnknownReason };

            foreach (RefusalReason reason in Enum.GetValues(typeof(RefusalReason)))
            {
                string text = RefusalText.For(new Refusal(reason));
                if (reason == RefusalReason.None)
                {
                    Assert.That(text, Is.Empty);
                    continue;
                }

                Assert.That(texts.Add(text), $"{reason} needs its own text in RefusalText, it has: \"{text}\"");
                Assert.That(text, Does.Not.EndWith(":"), reason.ToString());
            }
        }

        [Test]
        public void RefusalNamesWhatIsMissing()
        {
            ItemDefinition wood = TestDefinitions.Resource("Drewno");
            ItemDefinition stone = TestDefinitions.Resource("Kamień");
            ToolKind axe = TestDefinitions.ToolKind("Siekiera");
            BuildingDefinition workshop = TestDefinitions.Building("Warsztat");
            var missing = new[] { new ItemAmount(wood, 3), new ItemAmount(stone, 2) };

            Assert.That(RefusalText.For(new Refusal(RefusalReason.MissingItems, missing: missing)),
                Is.EqualTo("Brakuje: Drewno 3, Kamień 2"));
            Assert.That(RefusalText.For(new Refusal(RefusalReason.MissingTool, axe)),
                Is.EqualTo("Potrzebujesz narzędzia: siekiera"));
            Assert.That(RefusalText.For(new Refusal(RefusalReason.InventoryFull, wood)),
                Is.EqualTo("Nie uniesiesz więcej: Drewno"));
            Assert.That(RefusalText.For(new Refusal(RefusalReason.LevelTooLow, workshop)),
                Is.EqualTo("Najpierw ulepsz budynek: warsztat"));
            Assert.That(RefusalText.For(new Refusal(RefusalReason.AlreadyOwned, wood)),
                Is.EqualTo("Już to masz: Drewno"));
        }

        [Test]
        public void PiecesOfOneItemAddUpInOneMessage()
        {
            ItemDefinition wood = TestDefinitions.Resource("Drewno");
            ItemDefinition stone = TestDefinitions.Resource("Kamień");

            queue.ShowGain(wood, 1, now: 0f);
            queue.ShowGain(stone, 1, now: 1f);
            queue.ShowGain(wood, 2, now: 2f);

            Assert.That(VisibleTexts(), Is.EqualTo(new[] { "+3 Drewno", "+1 Kamień" }));
        }

        [Test]
        public void CountingStartsAgainWhenTheMessageIsGone()
        {
            ItemDefinition wood = TestDefinitions.Resource("Drewno");

            queue.ShowGain(wood, 5, now: 0f);
            queue.RemoveExpired(MessageQueue.VisibleSeconds);
            queue.ShowGain(wood, 1, now: MessageQueue.VisibleSeconds);

            Assert.That(VisibleTexts(), Is.EqualTo(new[] { "+1 Drewno" }));
        }

        [Test]
        public void MessageDisappearsAfterItsTime()
        {
            queue.Show(MessageKind.Info, "first", now: 10f);
            queue.Show(MessageKind.Info, "second", now: 11f);

            queue.RemoveExpired(now: 12.9f);
            Assert.That(VisibleTexts(), Is.EqualTo(new[] { "first", "second" }));

            queue.RemoveExpired(now: 13f);
            Assert.That(VisibleTexts(), Is.EqualTo(new[] { "second" }));

            Assert.That(queue.TryGetTimeToNextRemoval(13f, out float seconds), Is.True);
            Assert.That(seconds, Is.EqualTo(1f).Within(0.001f));

            queue.RemoveExpired(now: 14f);
            Assert.That(queue.Visible, Is.Empty);
            Assert.That(queue.TryGetTimeToNextRemoval(14f, out _), Is.False);
        }

        [Test]
        public void OnlyFourMessagesFitAndTheOldestGivesWay()
        {
            ItemDefinition wood = TestDefinitions.Resource("Drewno");
            queue.ShowGain(wood, 1, now: 0f);
            queue.Show(MessageKind.Info, "second", now: 0.1f);
            queue.Show(MessageKind.Info, "third", now: 0.2f);
            queue.Show(MessageKind.Info, "fourth", now: 0.3f);

            // The first message is fresh again, so the second one is now the oldest.
            queue.ShowGain(wood, 1, now: 0.4f);
            queue.Show(MessageKind.Info, "fifth", now: 0.5f);

            Assert.That(VisibleTexts(), Is.EqualTo(new[] { "+2 Drewno", "third", "fourth", "fifth" }));
        }

        [Test]
        public void SameTextIsNotRepeatedMoreOftenThanOnceASecond()
        {
            int shown = 0;
            queue.Added += _ => shown++;
            queue.Renewed += _ => shown++;

            queue.Show(MessageKind.Error, "same", now: 0f);
            queue.Show(MessageKind.Error, "same", now: 0.5f);
            queue.Show(MessageKind.Error, "same", now: 0.99f);
            Assert.That(shown, Is.EqualTo(1));

            queue.Show(MessageKind.Error, "same", now: 1f);
            Assert.That(shown, Is.EqualTo(2));
            Assert.That(VisibleTexts(), Is.EqualTo(new[] { "same" }), "a repeated text stays in one message");

            queue.RemoveExpired(now: 3.5f);
            Assert.That(VisibleTexts(), Is.EqualTo(new[] { "same" }), "a repeated message stays for the full time again");
        }

        [Test]
        public void TextPushedOutByNewerOnesIsStillLimited()
        {
            queue.Show(MessageKind.Error, "same", now: 0f);
            foreach (string text in new[] { "a", "b", "c", "d" })
                queue.Show(MessageKind.Info, text, now: 0.1f);

            queue.Show(MessageKind.Error, "same", now: 0.5f);
            Assert.That(VisibleTexts(), Has.No.Member("same"));

            queue.Show(MessageKind.Error, "same", now: 1f);
            Assert.That(VisibleTexts(), Has.Member("same"));
        }

        [Test]
        public void EmptyTextShowsNothing()
        {
            queue.Show(MessageKind.Info, RefusalText.For(Refusal.None), now: 0f);

            Assert.That(queue.Visible, Is.Empty);
        }

        private IEnumerable<string> VisibleTexts() => queue.Visible.Select(message => message.Text);
    }
}
