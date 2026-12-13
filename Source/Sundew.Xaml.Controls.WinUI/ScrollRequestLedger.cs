// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScrollRequestLedger.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.Collections.Generic;

/// <summary>
/// Keeps track of the offsets a scroll viewer was asked to scroll to and has not reported yet, so that the page stack
/// can tell its own scrolling from the user's. A WinUI scroll viewer applies ChangeView asynchronously, keeps offsets in
/// single precision and may round them to physical pixels; Uno's may apply one at once. Knows nothing of either, so that
/// it can be tested without a UI.
/// </summary>
internal sealed class ScrollRequestLedger
{
    /// <summary>
    /// How far, at most, the offset the scroll viewer reports may be from the offset asked for and still be taken as
    /// that request having been applied. The scroll viewer keeps offsets in single precision and may round them to
    /// physical pixels, so what it reports is close to, but not always exactly, what it was asked for.
    /// </summary>
    public const double AppliedTolerance = 1;

    /// <summary>
    /// The most scroll requests remembered as not yet applied. Every animation frame makes one, and they are applied
    /// within a frame or two, so more than this means requests the scroll viewer dropped.
    /// </summary>
    public const int MaxOutstandingRequests = 16;

    /// <summary>
    /// How long a scroll request is waited for. The scroll viewer applies one within a frame or two; one it has not
    /// reported by then was dropped or overtaken, and the offset it reports is the one.
    /// </summary>
    public static readonly TimeSpan RequestLifetime = TimeSpan.FromMilliseconds(500);

    // The offsets asked of the scroll viewer that it has not applied yet, oldest first. Until the scroll viewer reports
    // an offset, the stack is where it was last asked to be.
    private readonly List<ScrollRequest> outstanding = new();

    // The last applied request and the offset the scroll viewer reported for it, which may differ slightly. While the
    // scroll viewer stays there, the stack is at the requested offset, so that the controller recognizes it as its own.
    private double? appliedOffset;
    private double appliedViewerOffset;

    // The offset last told to the controller, to recognize a late report of it.
    private double knownOffset;

    // Out of the tree, where nothing is applied: requests wait for the scroll viewer to be shown again, however long.
    private bool isSuspended = true;

    /// <summary>
    /// Gets the number of requests not applied yet.
    /// </summary>
    public int OutstandingCount => this.outstanding.Count;

    /// <summary>
    /// Gets the offset last remembered as known to the controller.
    /// </summary>
    public double KnownOffset => this.knownOffset;

    /// <summary>
    /// Gets the offset the scroll viewer is at, or will be at once it has applied what it was asked to do. Reporting
    /// the offset it is still at while a change is outstanding would make the controller take its own scrolling for
    /// the user's.
    /// </summary>
    /// <param name="actual">The offset the scroll viewer reports.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The offset.</returns>
    public double Current(double actual, TimeSpan now)
    {
        this.PruneExpired(now);
        if (this.outstanding.Count > 0)
        {
            return this.outstanding[this.outstanding.Count - 1].Offset;
        }

        if (this.appliedOffset is { } applied && Math.Abs(actual - this.appliedViewerOffset) < 0.001)
        {
            return applied;
        }

        return actual;
    }

    /// <summary>
    /// Remembers the current offset as the one the controller knows of.
    /// </summary>
    /// <param name="actual">The offset the scroll viewer reports.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The current offset.</returns>
    public double Remember(double actual, TimeSpan now)
    {
        this.knownOffset = this.Current(actual, now);
        return this.knownOffset;
    }

    /// <summary>
    /// Records what became of asking the scroll viewer to scroll to <paramref name="target"/>.
    /// </summary>
    /// <param name="target">The offset asked for.</param>
    /// <param name="before">The offset the scroll viewer reported before it was asked.</param>
    /// <param name="after">The offset the scroll viewer reported right after it was asked.</param>
    /// <param name="accepted">Whether the scroll viewer took the request.</param>
    /// <param name="appliedNow">Whether the scroll viewer moved, or said it did, while it was asked.</param>
    /// <param name="now">The current time.</param>
    public void Request(double target, double before, double after, bool accepted, bool appliedNow, TimeSpan now)
    {
        if (!accepted)
        {
            return;
        }

        if (appliedNow)
        {
            // Applied at once, which a scroll viewer may do where it is not driven by a compositor of its own. Where it
            // is now is what counts, whatever was asked of it before, and also when it stopped short of the target: the
            // controller then asks again once the extent has caught up.
            this.outstanding.Clear();
            if (Math.Abs(after - target) <= AppliedTolerance)
            {
                this.SetApplied(target, after);
            }
            else
            {
                this.appliedOffset = null;
            }

            return;
        }

        if (this.outstanding.Count == 0 && Math.Abs(before - target) < 0.001)
        {
            // Already there: the scroll viewer has nothing to apply and will report nothing.
            this.SetApplied(target, before);
            return;
        }

        this.outstanding.Add(new ScrollRequest(target, now));
        if (this.outstanding.Count > MaxOutstandingRequests)
        {
            this.outstanding.RemoveAt(0);
        }
    }

    /// <summary>
    /// Promises <paramref name="target"/> while the scroll viewer cannot be asked, out of the tree: it is where the
    /// stack is from now on, and the offset to ask for once the scroll viewer is shown again.
    /// </summary>
    /// <param name="target">The offset.</param>
    /// <param name="now">The current time.</param>
    public void Promise(double target, TimeSpan now)
    {
        this.outstanding.Clear();
        this.outstanding.Add(new ScrollRequest(target, now));
    }

    /// <summary>
    /// The scroll viewer was taken out of the tree: requests no longer expire.
    /// </summary>
    public void Suspend() => this.isSuspended = true;

    /// <summary>
    /// The scroll viewer was shown again: the latest request, if any, is to be asked for again, and is waited for from
    /// now, however long it was out of the tree.
    /// </summary>
    /// <param name="now">The current time.</param>
    /// <returns>The offset to ask the scroll viewer for, or null.</returns>
    public double? Resume(TimeSpan now)
    {
        this.isSuspended = false;
        if (this.outstanding.Count == 0)
        {
            return null;
        }

        var latest = this.outstanding[this.outstanding.Count - 1].Offset;
        this.Promise(latest, now);
        return latest;
    }

    /// <summary>
    /// Matches the offset the scroll viewer reports against the offsets it was asked for. A view change for an older
    /// request is followed by one for a newer one. An offset that matches none was not the stack's doing: the user's,
    /// the scroll viewer clamping against a smaller extent, or a change of its own that a scrollbar arrow started
    /// before the stack stepped instead. Requests it can still apply count from then on, so that the stack's own
    /// scrolling wins over such a change as it would have had the two come in the other order.
    /// </summary>
    /// <param name="actual">The offset the scroll viewer reports.</param>
    /// <param name="scrollableHeight">How far the scroll viewer can scroll.</param>
    /// <param name="now">The current time.</param>
    /// <returns><c>true</c> if the scroll viewer is somewhere the stack did not ask for.</returns>
    public bool Reconcile(double actual, double scrollableHeight, TimeSpan now)
    {
        this.PruneExpired(now);
        for (var i = this.outstanding.Count - 1; i >= 0; i--)
        {
            if (Math.Abs(this.outstanding[i].Offset - actual) > AppliedTolerance)
            {
                continue;
            }

            if (i == this.outstanding.Count - 1)
            {
                this.SetApplied(this.outstanding[i].Offset, actual);
                this.outstanding.Clear();
            }
            else
            {
                this.outstanding.RemoveRange(0, i + 1);
            }

            return false;
        }

        if (this.outstanding.Count == 0 && Math.Abs(actual - this.knownOffset) <= AppliedTolerance)
        {
            // A late report of where the stack already is.
            this.SetApplied(this.knownOffset, actual);
            return false;
        }

        this.appliedOffset = null;
        var max = Math.Max(0, scrollableHeight);
        this.outstanding.RemoveAll(request => request.Offset > max + AppliedTolerance);
        return true;
    }

    /// <summary>
    /// Forgets what the scroll viewer was asked to do: the user has taken over, and the offset it reports is the one.
    /// </summary>
    public void Forget()
    {
        this.outstanding.Clear();
        this.appliedOffset = null;
    }

    private void PruneExpired(TimeSpan now)
    {
        if (this.isSuspended)
        {
            return;
        }

        while (this.outstanding.Count > 0 && now - this.outstanding[0].Time > RequestLifetime)
        {
            this.outstanding.RemoveAt(0);
        }
    }

    private void SetApplied(double requested, double reported)
    {
        this.appliedOffset = requested;
        this.appliedViewerOffset = reported;
    }

    /// <summary>
    /// An offset the scroll viewer was asked to scroll to, and when.
    /// </summary>
    private readonly record struct ScrollRequest(double Offset, TimeSpan Time);
}
