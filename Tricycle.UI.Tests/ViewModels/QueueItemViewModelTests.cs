using System.ComponentModel;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.Models.Templates;
using Tricycle.UI.Localization;
using Tricycle.UI.Models;
using Tricycle.UI.ViewModels;

namespace Tricycle.UI.Tests.ViewModels
{
    [TestClass]
    public class QueueItemViewModelTests
    {
        [TestInitialize]
        public void Setup()
        {
            Strings.SetLanguage(Language.English);
        }

        [TestCleanup]
        public void Cleanup()
        {
            Strings.SetLanguage(Language.English);
        }

        QueueItemViewModel CreateItem()
        {
            return new QueueItemViewModel("source.mkv", "destination.mp4", new JobTemplate());
        }

        [TestMethod]
        public void NewItemIsPending()
        {
            var item = CreateItem();

            Assert.AreEqual(QueueStatus.Pending, item.Status);
            Assert.AreEqual("Pending", item.StatusText);
        }

        [TestMethod]
        public void ExposesSourceDestinationAndSettings()
        {
            var settings = new JobTemplate();
            var item = new QueueItemViewModel("source.mkv", "destination.mp4", settings);

            Assert.AreEqual("source.mkv", item.SourceName);
            Assert.AreEqual("destination.mp4", item.DestinationName);
            Assert.AreSame(settings, item.Settings);
        }

        [TestMethod]
        public void DisplaysTheSourceNameWithoutALabel()
        {
            var item = CreateItem();

            Assert.IsNull(item.Label);
            Assert.AreEqual("source.mkv", item.DisplayName);
        }

        [TestMethod]
        public void DisplaysTheLabelWhenSet()
        {
            var item = new QueueItemViewModel("source.mkv", "destination.mp4", new JobTemplate(), "title01 1/3");

            Assert.AreEqual("title01 1/3", item.Label);
            Assert.AreEqual("title01 1/3", item.DisplayName);
        }

        [TestMethod]
        public void StatusTextFollowsTheStatus()
        {
            var item = CreateItem();

            item.Status = QueueStatus.Running;
            Assert.AreEqual("Running", item.StatusText);

            item.Status = QueueStatus.Completed;
            Assert.AreEqual("Completed", item.StatusText);

            item.Status = QueueStatus.Failed;
            Assert.AreEqual("Failed", item.StatusText);

            item.Status = QueueStatus.Cancelled;
            Assert.AreEqual("Cancelled", item.StatusText);
        }

        [TestMethod]
        public void StatusTextIsLocalized()
        {
            Strings.SetLanguage(Language.French);

            var item = CreateItem();
            item.Status = QueueStatus.Completed;

            Assert.AreEqual("Terminé", item.StatusText);
        }

        [TestMethod]
        public void CannotRemoveARunningItem()
        {
            var item = CreateItem();

            Assert.IsTrue(item.CanRemove);

            item.Status = QueueStatus.Running;

            Assert.IsFalse(item.CanRemove);
            Assert.IsFalse(item.RemoveCommand.CanExecute(null));
        }

        [TestMethod]
        public void CanRemoveAnItemAgainAfterItFinishes()
        {
            var item = CreateItem();

            item.Status = QueueStatus.Running;
            item.Status = QueueStatus.Completed;

            Assert.IsTrue(item.CanRemove);
            Assert.IsTrue(item.RemoveCommand.CanExecute(null));
        }

        [TestMethod]
        public void RemoveCommandRaisesRemoved()
        {
            var item = CreateItem();
            QueueItemViewModel removed = null;

            item.Removed += i => removed = i;
            item.RemoveCommand.Execute(null);

            Assert.AreSame(item, removed);
        }

        [TestMethod]
        public void StatusChangeRaisesPropertyChanged()
        {
            var item = CreateItem();
            var changed = new System.Collections.Generic.List<string>();

            ((INotifyPropertyChanged)item).PropertyChanged += (s, e) => changed.Add(e.PropertyName);
            item.Status = QueueStatus.Running;

            CollectionAssert.Contains(changed, nameof(QueueItemViewModel.Status));
            CollectionAssert.Contains(changed, nameof(QueueItemViewModel.StatusText));
            CollectionAssert.Contains(changed, nameof(QueueItemViewModel.CanRemove));
        }

        [TestMethod]
        public void SettingTheSameStatusDoesNotRaisePropertyChanged()
        {
            var item = CreateItem();
            int count = 0;

            ((INotifyPropertyChanged)item).PropertyChanged += (s, e) => count++;
            item.Status = QueueStatus.Pending;

            Assert.AreEqual(0, count);
        }

        [TestMethod]
        public void GetStatusNameCoversEveryStatus()
        {
            foreach (QueueStatus status in System.Enum.GetValues(typeof(QueueStatus)))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(QueueItemViewModel.GetStatusName(status)), status.ToString());
            }
        }
    }
}
