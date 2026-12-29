// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationDialog.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Identification;
using Sundew.Navigation.Internal;

/// <summary>
/// A dialog: a navigator of its own, shown above the page that opened it.
/// </summary>
public sealed class NavigationDialog
{
    private const string NavigatorName = "dialog";
    private readonly NavigationSession session;
    private readonly ResultWaiter? waiter;
    private bool isShown;

    internal NavigationDialog(NavigationSession session, NavigationPage owner, ResultRequest request, ResultWaiter? waiter, NavigatorSnapshot? saved)
    {
        this.session = session;
        this.OwnerPage = owner;
        this.Request = request;
        this.waiter = waiter;
        this.NavigatorCore = new Navigator(session, NavigatorName, session.CacheCapacity, this, saved, saved == null);
    }

    /// <summary>
    /// Gets the navigator the container shows.
    /// </summary>
    public INavigator Navigator => this.NavigatorCore;

    /// <summary>
    /// Gets the page that opened the dialog. A presenter shows the dialog above it, see <see cref="NavigationPage.Host"/>.
    /// </summary>
    public NavigationPage OwnerPage { get; }

    /// <summary>
    /// Gets the entry that opened the dialog.
    /// </summary>
    public NavigationEntry Owner => this.OwnerPage.Entry;

    /// <summary>
    /// Gets what was opened.
    /// </summary>
    public ResultRequest Request { get; }

    /// <summary>
    /// Gets a value indicating whether the dialog is closed.
    /// </summary>
    public bool IsClosed { get; private set; }

    internal Navigator NavigatorCore { get; }

    /// <summary>
    /// Closes the dialog without a result, unless one of its pages refuses.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><c>true</c>, if the dialog is closed, otherwise <c>false</c>.</returns>
    public async ValueTask<bool> CloseAsync(CancellationToken cancellationToken = default)
    {
        await this.LeaveAsync(null, cancellationToken);
        return this.IsClosed;
    }

    internal static NavigationDialog Restore(NavigationSession session, NavigationPage owner, DialogSnapshot snapshot)
    {
        return new NavigationDialog(session, owner, snapshot.Request.ToRequest(), null, snapshot.Navigator);
    }

    internal async ValueTask<NavigationResult> OpenAsync(NavigationStep step, CancellationToken cancellationToken)
    {
        this.OwnerPage.AddDialog(this);
        try
        {
            var result = await this.NavigatorCore.GoToAsync(step, cancellationToken);
            if (result is not NavigationResult.Navigated)
            {
                this.Discard();
                return result;
            }

            await this.ShowAsync();
            return result;
        }
        catch
        {
            this.Discard();
            throw;
        }
    }

    internal async ValueTask ShowAsync()
    {
        // The first page may have given its result right away.
        if (!this.IsClosed)
        {
            this.isShown = true;
            this.session.NotifyChanged();
            try
            {
                await this.session.DialogPresenter!.ShowAsync(this);
            }
            catch
            {
                this.isShown = false;
                throw;
            }
        }
    }

    internal ValueTask<NavigationResult> LeaveAsync(Completion? completion, CancellationToken cancellationToken)
    {
        if (this.IsClosed)
        {
            return ValueTask.FromResult<NavigationResult>(new NavigationResult.Superseded());
        }

        completion?.EnsureFits(this.waiter);
        return this.NavigatorCore.RunAsync(
            NavigationMode.Close,
            null,
            completion != null,
            () =>
            {
                var errors = new CallbackErrors();
                this.Close(completion, errors);
                errors.Throw();
                return new NavigationResult.Navigated(this.Owner);
            },
            cancellationToken);
    }

    internal void Close(Completion? completion, CallbackErrors errors)
    {
        if (this.IsClosed)
        {
            return;
        }

        this.IsClosed = true;
        this.OwnerPage.RemoveDialog(this);
        this.NavigatorCore.Deactivate(NavigationMode.Close, errors);
        errors.Run(this.NavigatorCore.Discard);
        this.session.NotifyChanged();

        // The container goes first, so whoever gets the result can open the next one.
        this.session.AddPresenterAction(async () =>
        {
            try
            {
                if (this.isShown)
                {
                    await this.session.DialogPresenter!.CloseAsync(this);
                }
            }
            finally
            {
                if (completion != null)
                {
                    completion.Deliver(this.waiter, this.Request, this.OwnerPage.ViewModel);
                }
                else
                {
                    this.waiter?.Cancel();
                }
            }
        });
    }

    internal DialogSnapshot Capture()
    {
        return new DialogSnapshot(ResultRequestSnapshot.From(this.Request), this.NavigatorCore.Capture(true));
    }

    internal void Discard()
    {
        if (this.IsClosed)
        {
            return;
        }

        this.IsClosed = true;
        this.OwnerPage.RemoveDialog(this);
        this.waiter?.Cancel();
        if (this.isShown)
        {
            this.session.AddPresenterAction(() => this.session.DialogPresenter!.CloseAsync(this));
        }

        this.NavigatorCore.Discard();
        this.session.NotifyChanged();
    }
}
