using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;
using IIM.Shared.Models;
namespace ChatUI.Shared.Validators
{


	public class AdminAccountModelValidator : AbstractValidator<AdminAccountModel>
	{
		public AdminAccountModelValidator()
		{
			RuleFor(x => x.Email)
				.NotEmpty().WithMessage("Email is required.")
				.EmailAddress().WithMessage("Invalid email.");

			RuleFor(x => x.UserName)
				.NotEmpty().WithMessage("Username is required.");

			RuleFor(x => x.Password)
				.NotEmpty().WithMessage("Password is required.")
				.MinimumLength(6).WithMessage("Minimum 6 characters.");

			RuleFor(x => x.ConfirmPassword)
				.NotEmpty().WithMessage("Confirm your password.")
				.Equal(x => x.Password).WithMessage("Passwords do not match.");
		}
	}


}
