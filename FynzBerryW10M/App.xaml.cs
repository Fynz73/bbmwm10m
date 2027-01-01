using System;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.ApplicationModel.ExtendedExecution;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using FynzBerryW10M.Pages;
using FynzBerryW10M.Services;

namespace FynzBerryW10M
{
    sealed partial class App : Application
    {
        private ExtendedExecutionSession _extSession;

        public App()
        {
            this.InitializeComponent();
            this.EnteredBackground += OnEnteredBackground;
            this.LeavingBackground += OnLeavingBackground;
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            Frame rootFrame = Window.Current.Content as Frame;
            if (rootFrame == null)
            {
                rootFrame = new Frame();
                Window.Current.Content = rootFrame;
                SystemNavigationManager.GetForCurrentView().BackRequested += OnBackRequested;
            }

            if (rootFrame.Content == null)
            {
                if (SessionStore.IsLoggedIn())
                    rootFrame.Navigate(typeof(MainPage));
                else
                    rootFrame.Navigate(typeof(LoginPage));
            }
            Window.Current.Activate();
        }

        private async void OnEnteredBackground(object sender, EnteredBackgroundEventArgs e)
        {
            var deferral = e.GetDeferral();
            try
            {
                if (SessionStore.IsLoggedIn())
                {
                    if (_extSession == null)
                    {
                        var session = new ExtendedExecutionSession
                        {
                            Reason = ExtendedExecutionReason.Unspecified,
                            Description = "FynzBerry BBM background notifications"
                        };
                        session.Revoked += (s, args) =>
                        {
                            try { session.Dispose(); } catch { }
                            if (_extSession == session) _extSession = null;
                        };
                        var result = await session.RequestExtensionAsync();
                        if (result == ExtendedExecutionResult.Allowed)
                            _extSession = session;
                        else
                            session.Dispose();
                    }
                    NotificationHelper.StartBackgroundPoll();
                }
            }
            catch { }
            finally
            {
                deferral.Complete();
            }
        }

        private void OnLeavingBackground(object sender, LeavingBackgroundEventArgs e)
        {
            try
            {
                NotificationHelper.StopBackgroundPoll();
                if (_extSession != null)
                {
                    _extSession.Dispose();
                    _extSession = null;
                }
            }
            catch { }
        }

        private void OnBackRequested(object sender, BackRequestedEventArgs e)
        {
            Frame rootFrame = Window.Current.Content as Frame;
            if (rootFrame != null && rootFrame.CanGoBack)
            {
                e.Handled = true;
                rootFrame.GoBack();
            }
        }
    }
}
