using System;
using System.Collections.Generic;
using System.Text;

namespace ChatUI.Services
{
	public class JwtMessageHandler : DelegatingHandler
	{
		protected override async Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request, CancellationToken cancellationToken)
		{
			var token = await SecureStorage.Default.GetAsync("jwt");

			if (!string.IsNullOrEmpty(token))
			{
				request.Headers.Authorization =
					new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
			}

			return await base.SendAsync(request, cancellationToken);
		}
	}

}
