namespace Cake.Issues.Reporting.Sarif;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Cake.Core.Diagnostics;
using Cake.Core.IO;
using Microsoft.CodeAnalysis.Sarif;
using Newtonsoft.Json;

/// <summary>
/// Generator for creating SARIF compatible reports.
/// </summary>
internal class SarifIssueReportGenerator : IssueReportFormat
{
    /// <summary>
    /// The symbolic name for the repository root location, used in UriBaseIds.
    /// </summary>
    internal const string RepoRootUriBaseId = "REPOROOT";

    /// <summary>
    /// The name of the result object property bag property that holds the rule URL in the
    /// unusual case where the ruleId is absent but the URL is present.
    /// </summary>
    internal const string RuleUrlPropertyName = "RuleUrl";

    /// <summary>
    /// The name of the result object property bag property that holds the rule name when the ruleId is absent.
    /// </summary>
    internal const string RuleNamePropertyName = "RuleName";

    /// <summary>
    /// The name of the result object property bag property that holds a snippet without a known position.
    /// </summary>
    internal const string SnippetPropertyName = "Snippet";

    private readonly SarifIssueReportFormatSettings sarifIssueReportFormatSettings;
    private List<ReportingDescriptor> rules;
    private Dictionary<string, int> ruleIndices;
    private List<Artifact> artifacts;
    private Dictionary<(string UriBaseId, string Uri, string SourceLanguage), int> artifactIndices;

    /// <summary>
    /// Initializes a new instance of the <see cref="SarifIssueReportGenerator"/> class.
    /// </summary>
    /// <param name="log">The Cake log context.</param>
    /// <param name="settings">Settings for reading the log file.</param>
    public SarifIssueReportGenerator(ICakeLog log, SarifIssueReportFormatSettings settings)
        : base(log)
    {
        settings.NotNull();

        this.sarifIssueReportFormatSettings = settings;
    }

    /// <inheritdoc />
    protected override FilePath InternalCreateReport(IEnumerable<IIssue> issues)
    {
        this.Log.Information("Creating report '{0}'", this.Settings.OutputFilePath.FullPath);

        List<SarifIssue> sarifIssues = [];

        if (this.sarifIssueReportFormatSettings.BaselineGuid != Guid.Empty)
        {
            var issueComparerOnlyPersistentProperties = new IIssueComparer(true);

            // Always ignore file link, since it might contain commit ID which is different even on identical issues
            // from different runs.
            var issueComparerAllProperties = new IIssueComparer(IIssueProperty.FileLink);

            var unchangedIssues = new List<IIssue>();
            var updatedIssues = new List<IIssue>();
            var newIssues = new List<IIssue>();

            var existingIssuesSet =
                new HashSet<IIssue>(this.sarifIssueReportFormatSettings.ExistingIssues, issueComparerAllProperties);

            foreach (var issue in issues)
            {
                if (existingIssuesSet.Contains(issue))
                {
                    unchangedIssues.Add(issue);
                }
                else if (existingIssuesSet.Contains(issue, issueComparerOnlyPersistentProperties))
                {
                    updatedIssues.Add(issue);
                }
                else
                {
                    newIssues.Add(issue);
                }
            }

            var absentIssues =
                this.sarifIssueReportFormatSettings.ExistingIssues.Except(issues, issueComparerOnlyPersistentProperties);

            sarifIssues.AddRange(newIssues.Select(issue => new SarifIssue { BaselineState = BaselineState.New, Issue = issue }));
            sarifIssues.AddRange(updatedIssues.Select(issue => new SarifIssue { BaselineState = BaselineState.Updated, Issue = issue }));
            sarifIssues.AddRange(unchangedIssues.Select(issue => new SarifIssue { BaselineState = BaselineState.Unchanged, Issue = issue }));
            sarifIssues.AddRange(absentIssues.Select(issue => new SarifIssue { BaselineState = BaselineState.Absent, Issue = issue }));
        }
        else
        {
            sarifIssues.AddRange(issues.Select(issue => new SarifIssue() { Issue = issue }));
        }

        var settings = new JsonSerializerSettings()
        {
            Formatting = Formatting.Indented,
        };

        var assembly = Assembly.GetAssembly(typeof(SarifIssueReportGenerator));
        var versionInfo = FileVersionInfo.GetVersionInfo(assembly.Location);
        var log = new SarifLog
        {
            Runs = [],
        };

        if (sarifIssues.Count > 0)
        {
            foreach (var issueGroup in from sarifIssue in sarifIssues group sarifIssue by new { sarifIssue.Issue.ProviderType, sarifIssue.Issue.Run })
            {
                this.rules = [];
                this.ruleIndices = [];
                this.artifacts = [];
                this.artifactIndices = [];

                Run run = new()
                {
                    Tool =
                        new Tool
                        {
                            Driver =
                                new ToolComponent
                                {
                                    Name = issueGroup.Key.ProviderType,
                                    Version = versionInfo.FileVersion,
                                    InformationUri = new Uri("https://cakeissues.net"),
                                },
                        },
                    Results =
                        (from sarifIssue in issueGroup
                         select this.GetResult(sarifIssue)).ToList(),
                    Artifacts = this.artifacts.Count > 0 ? this.artifacts : null,
                    OriginalUriBaseIds = new Dictionary<string, ArtifactLocation>
                    {
                        [RepoRootUriBaseId] =
                            new()
                            {
                                Uri = new Uri(this.Settings.RepositoryRoot.FullPath.WithEnding("\\"), UriKind.Absolute),
                            },
                    },
                };

                if (!string.IsNullOrEmpty(issueGroup.Key.Run) ||
                    (this.sarifIssueReportFormatSettings.CorrelationGuid != Guid.Empty) ||
                    (this.sarifIssueReportFormatSettings.Guid != Guid.Empty))
                {
                    run.AutomationDetails = new RunAutomationDetails();

                    if (!string.IsNullOrEmpty(issueGroup.Key.Run))
                    {
                        run.AutomationDetails.Id = issueGroup.Key.Run;
                    }

                    if (this.sarifIssueReportFormatSettings.CorrelationGuid != Guid.Empty)
                    {
                        run.AutomationDetails.CorrelationGuid = this.sarifIssueReportFormatSettings.CorrelationGuid;
                    }

                    if (this.sarifIssueReportFormatSettings.Guid != Guid.Empty)
                    {
                        run.AutomationDetails.Guid = this.sarifIssueReportFormatSettings.Guid;
                    }
                }

                if (this.sarifIssueReportFormatSettings.BaselineGuid != Guid.Empty)
                {
                    run.BaselineGuid = this.sarifIssueReportFormatSettings.BaselineGuid;
                }

                if (this.rules.Count != 0)
                {
                    run.Tool.Driver.Rules = this.rules;
                }

                log.Runs.Add(run);
            }
        }

        var sarifText = JsonConvert.SerializeObject(log, settings);
        File.WriteAllText(this.Settings.OutputFilePath.FullPath, sarifText);

        return this.Settings.OutputFilePath;
    }

    private Result GetResult(SarifIssue sarifIssue)
    {
        sarifIssue.NotNull();
        sarifIssue.Issue.NotNull();

        var location = sarifIssue.Issue.Location();

        var result =
            new Result
            {
                RuleId = sarifIssue.Issue.RuleId,
                Message =
                    new Message
                    {
                        Text = sarifIssue.Issue.MessageText,
                        Markdown = sarifIssue.Issue.MessageMarkdown,
                    },
                Kind = sarifIssue.Issue.Kind(),
                Level = sarifIssue.Issue.Level(),
                BaselineState = sarifIssue.BaselineState,
            };

        if (!string.IsNullOrEmpty(sarifIssue.Issue.Snippet) && !sarifIssue.Issue.Line.HasValue)
        {
            result.SetProperty(SnippetPropertyName, sarifIssue.Issue.Snippet);
        }

        if (location != null)
        {
            var artifactLocation = location.PhysicalLocation.ArtifactLocation;

            if (artifactLocation == null || !string.IsNullOrWhiteSpace(sarifIssue.Issue.SourceLanguage))
            {
                var key = (
                    artifactLocation?.UriBaseId,
                    artifactLocation?.Uri?.OriginalString,
                    sarifIssue.Issue.SourceLanguage);

                if (!this.artifactIndices.TryGetValue(key, out var artifactIndex))
                {
                    artifactIndex = this.artifacts.Count;
                    this.artifactIndices.Add(key, artifactIndex);
                    this.artifacts.Add(
                        new Artifact
                        {
                            Location = artifactLocation == null
                                ? null
                                : new ArtifactLocation
                                {
                                    UriBaseId = artifactLocation.UriBaseId,
                                    Uri = artifactLocation.Uri,
                                },
                            SourceLanguage = sarifIssue.Issue.SourceLanguage,
                        });
                }

                if (artifactLocation == null)
                {
                    location.PhysicalLocation.ArtifactLocation = new ArtifactLocation { Index = artifactIndex };
                }
                else
                {
                    artifactLocation.Index = artifactIndex;
                }
            }

            result.Locations = [location];
        }

        if (!string.IsNullOrEmpty(sarifIssue.Issue.RuleId))
        {
            if ((sarifIssue.Issue.RuleUrl != null) || !string.IsNullOrEmpty(sarifIssue.Issue.RuleName))
            {
                if (!this.ruleIndices.TryGetValue(sarifIssue.Issue.RuleId, out var value))
                {
                    value = this.rules.Count;
                    this.ruleIndices.Add(sarifIssue.Issue.RuleId, value);
                    this.rules.Add(
                        new ReportingDescriptor
                        {
                            Id = sarifIssue.Issue.RuleId,
                            Name = sarifIssue.Issue.RuleName,
                            HelpUri = sarifIssue.Issue.RuleUrl,
                        });
                }
                else
                {
                    var rule = this.rules[value];
                    rule.Name ??= sarifIssue.Issue.RuleName;
                    rule.HelpUri ??= sarifIssue.Issue.RuleUrl;
                }

                result.RuleIndex = value;
            }
        }
        else
        {
            if (sarifIssue.Issue.RuleUrl != null)
            {
                result.SetProperty(RuleUrlPropertyName, sarifIssue.Issue.RuleUrl);
            }

            if (!string.IsNullOrEmpty(sarifIssue.Issue.RuleName))
            {
                result.SetProperty(RuleNamePropertyName, sarifIssue.Issue.RuleName);
            }
        }

        return result;
    }

    /// <summary>
    /// Contains the <see cref="BaselineState"/> and <see cref="IIssue"/>.
    /// </summary>
    private sealed class SarifIssue
    {
        /// <summary>
        /// Gets the BaselineState for the <see cref="SarifIssue"/>.
        /// </summary>
        public BaselineState BaselineState { get; init; }

        /// <summary>
        /// Gets the <see cref="IIssue"/> for the <see cref="SarifIssue"/>.
        /// </summary>
        public IIssue Issue { get; init; }
    }
}