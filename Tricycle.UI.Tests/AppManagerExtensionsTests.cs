using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Tricycle.UI.Tests
{
    [TestClass]
    public class AppManagerExtensionsTests
    {
        IAppManager _appManager;

        [TestInitialize]
        public void Setup()
        {
            _appManager = Substitute.For<IAppManager>();
        }

        [TestMethod]
        public void IsTemplateActionsEnabledReturnsFalseForNullAppManager()
        {
            IAppManager appManager = null;

            Assert.IsFalse(appManager.IsTemplateActionsEnabled());
        }

        [TestMethod]
        public void IsTemplateActionsEnabledReturnsFalseWhenSourceIsNotValid()
        {
            _appManager.IsValidSourceSelected.Returns(false);

            Assert.IsFalse(_appManager.IsTemplateActionsEnabled());
        }

        [TestMethod]
        public void IsTemplateActionsEnabledReturnsFalseWhenBusy()
        {
            _appManager.IsValidSourceSelected.Returns(true);
            _appManager.IsBusy.Returns(true);

            Assert.IsFalse(_appManager.IsTemplateActionsEnabled());
        }

        [TestMethod]
        public void IsTemplateActionsEnabledReturnsFalseWhenModalIsOpen()
        {
            _appManager.IsValidSourceSelected.Returns(true);
            _appManager.IsModalOpen.Returns(true);

            Assert.IsFalse(_appManager.IsTemplateActionsEnabled());
        }

        [TestMethod]
        public void IsTemplateActionsEnabledReturnsTrueWhenSourceIsValidAndAppIsAvailable()
        {
            _appManager.IsValidSourceSelected.Returns(true);
            _appManager.IsBusy.Returns(false);
            _appManager.IsModalOpen.Returns(false);

            Assert.IsTrue(_appManager.IsTemplateActionsEnabled());
        }

        [TestMethod]
        public void IsTemplateActionsEnabledTracksAppManagerState()
        {
            var appManager = new AppManagerTests.MockAppManager();

            Assert.IsFalse(appManager.IsTemplateActionsEnabled());

            appManager.RaiseSourceSelected(true);

            Assert.IsTrue(appManager.IsTemplateActionsEnabled());

            appManager.RaiseBusy();

            Assert.IsFalse(appManager.IsTemplateActionsEnabled());

            appManager.RaiseReady();

            Assert.IsTrue(appManager.IsTemplateActionsEnabled());

            appManager.RaiseModalOpened(Modal.Preview);

            Assert.IsFalse(appManager.IsTemplateActionsEnabled());

            appManager.RaiseModalClosed();

            Assert.IsTrue(appManager.IsTemplateActionsEnabled());
        }
    }
}
