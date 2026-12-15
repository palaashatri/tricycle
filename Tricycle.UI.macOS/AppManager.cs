using System;
using AppKit;
using CoreGraphics;
using Tricycle.UI.Localization;

namespace Tricycle.UI.macOS
{
    public class AppManager : AppManagerBase
    {
        NSWindow _mainWindow;

        public AppManager(NSWindow mainWindow)
        {
            _mainWindow = mainWindow;
        }

        public override void Alert(string title, string message, Severity severity)
        {
            using (var alert = NSAlert.WithMessage(title,
                                                   Strings.Get("Ok"),
                                                   null,
                                                   null,
                                                   message))
            {
                alert.RunSheetModal(_mainWindow);
            }
        }

        public override bool Confirm(string title, string message)
        {
            const int OK = 0;

            using (var alert = NSAlert.WithMessage(title,
                                                   Strings.Get("Cancel"),
                                                   Strings.Get("Ok"),
                                                   null,
                                                   message))
            {
                alert.AlertStyle = NSAlertStyle.Critical;

                return alert.RunSheetModal(_mainWindow) == OK;
            }
        }

        public override string Ask(string title, string message, string defaultValue)
        {
            const int OK = 1;
            string response = null;

            using (var alert = NSAlert.WithMessage(title,
                                                   Strings.Get("Ok"),
                                                   Strings.Get("Cancel"),
                                                   null,
                                                   message))
            {
                using (var input = new NSTextField(new CGRect(0, 0, 200, 24)))
                {
                    alert.AccessoryView = input;
                    nint result;

                    do
                    {
                        input.StringValue = defaultValue;

                        result = alert.RunSheetModal(_mainWindow);

                        input.ValidateEditing();
                    }
                    while ((result == OK) && string.IsNullOrWhiteSpace(input.StringValue));

                    if (result == OK)
                    {
                        response = input.StringValue;
                    }
                }
            }

            return response;
        }
    }
}