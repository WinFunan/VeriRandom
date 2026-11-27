using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SecRandom.Shared.Models.Profile;

namespace SecRandom.ViewModels.MainPages;

/// <summary>
///     证明确认页的"回放"入口。回放只呈现历史证明里的成员与顺序，
///     既不写历史也不消耗临时记录，因此它必须完全绕开正常抽取的提交路径。
/// </summary>
public sealed partial class RollCallPageViewModel
{
    /// <summary>
    ///     进入回放：把页面显示区临时切到证明里的名单/数量，并返回一个恢复原来显示状态的句柄。
    /// </summary>
    public IDisposable BeginProofPlayback(
        string? rosterName,
        int candidateCount,
        int resultCount,
        int rosterEntryCount = 0)
    {
        var displayTotalCount = rosterEntryCount > 0 ? rosterEntryCount : candidateCount;
        var state = new ProofPlaybackDisplayState(
            this,
            SelectedStudentListName,
            DrawCount,
            TotalCount,
            RemainingCount);

        _isApplyingSelectionRefresh = true;
        try
        {
            if (!string.IsNullOrWhiteSpace(rosterName) && StudentListNames.Contains(rosterName))
                SelectedStudentListName = rosterName;

            DrawCount = Math.Clamp(resultCount, 1, Math.Max(1, candidateCount));
        }
        finally
        {
            _isApplyingSelectionRefresh = false;
        }

        TotalCount = Math.Max(0, displayTotalCount);
        // 证明可能已经过滤过原始名单，剩余数按冻结的候选池计算。
        RemainingCount = Math.Max(0, candidateCount);
        NotifyProofPlaybackDisplayState();
        return state;
    }

    private void NotifyProofPlaybackDisplayState()
    {
        OnPropertyChanged(nameof(SelectedStudentListName));
        OnPropertyChanged(nameof(DrawCount));
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(RemainingCount));
        OnPropertyChanged(nameof(CountSummary));
        OnPropertyChanged(nameof(CanStartDraw));
    }

    private sealed class ProofPlaybackDisplayState(
        RollCallPageViewModel owner,
        string selectedStudentListName,
        int drawCount,
        int totalCount,
        int remainingCount) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            owner._isApplyingSelectionRefresh = true;
            try
            {
                owner.SelectedStudentListName = selectedStudentListName;
                owner.DrawCount = drawCount;
            }
            finally
            {
                owner._isApplyingSelectionRefresh = false;
            }

            owner.TotalCount = totalCount;
            owner.RemainingCount = remainingCount;
            owner.NotifyProofPlaybackDisplayState();
        }
    }

    /// <summary>在点名页直接回放一份历史证明，不写历史、不消耗临时记录。</summary>
    public async Task PlayProofPlaybackAsync(
        IReadOnlyList<string> candidates,
        IReadOnlyList<string> results,
        CancellationToken cancellationToken)
    {
        IsDrawing = true;
        try
        {
            var pool = candidates.Where(static value => !string.IsNullOrWhiteSpace(value)).ToArray();
            var playbackCount = Math.Max(1, results.Count);
            for (var iteration = 0; iteration < 16; iteration++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var offset = pool.Length == 0 ? 0 : iteration % pool.Length;
                var frame = pool.Length == 0
                    ? results.Take(playbackCount).ToArray()
                    : pool.Skip(offset).Concat(pool.Take(offset)).Take(playbackCount).ToArray();
                _lastResultStudents = frame.Select(static text => new Student { Name = text, Id = text }).ToList();
                RefreshResultItems();
                IsResultVisible = true;
                TriggerPreviewAnimation();
                await Task.Delay(90, cancellationToken).ConfigureAwait(true);
            }

            _lastResultStudents = results.Take(playbackCount)
                .Select(static text => new Student { Name = text, Id = text })
                .ToList();
            RefreshResultItems();
            ResultText = string.Join(
                Langs.MainPages.RollCall.Resources.M_ResultSeparator,
                ResultItems.Select(item => item.DisplayText));
            IsResultVisible = true;
            RemainingCount = Math.Max(0, pool.Length - results.Count);
            OnPropertyChanged(nameof(RemainingCount));
            OnPropertyChanged(nameof(CountSummary));
            TriggerResultAnimation();
            OnPropertyChanged(nameof(ResultText));
        }
        finally
        {
            IsDrawing = false;
        }
    }
}
