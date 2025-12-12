#if WINDOWS
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
#endif

namespace ChatUI;

public partial class MainPage : ContentPage
{
	public MainPage()
	{
		InitializeComponent();

#if WINDOWS
        blazorWebView.HandlerChanged += OnBlazorWebViewHandlerChanged;
#endif
	}

#if WINDOWS
private async void OnBlazorWebViewHandlerChanged(object sender, EventArgs e)
{
    if (blazorWebView.Handler?.PlatformView is WebView2 wv2)
    {
        await wv2.EnsureCoreWebView2Async();

        // Inject hotkey via JavaScript (Ctrl+Shift+I)
        await wv2.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(@"
            document.addEventListener('keydown', (e) => {
                if (e.ctrlKey && e.shiftKey && e.key === 'I') {
                    chrome.webview.postMessage('open-devtools');
                }
            });
        ");

        // Listen for JS message
        wv2.CoreWebView2.WebMessageReceived += (_, msg) =>
        {
            if (msg.TryGetWebMessageAsString() == "open-devtools")
                wv2.CoreWebView2.OpenDevToolsWindow();
        };
    }
}
#endif


	private async void OpenDevTools_Clicked(object sender, EventArgs e)
	{
#if WINDOWS
        if (blazorWebView.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.WebView2 wv2)
        {
            await wv2.EnsureCoreWebView2Async();
            wv2.CoreWebView2.OpenDevToolsWindow();
        }
#endif
	}
}
