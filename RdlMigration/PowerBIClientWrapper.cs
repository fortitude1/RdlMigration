// Copyright (c) 2019 Microsoft Corporation. All Rights Reserved.
// Licensed under the MIT License (MIT)

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.IdentityModel.Clients.ActiveDirectory;
using Microsoft.PowerBI.Api;
using Microsoft.PowerBI.Api.Models;

using static RdlMigration.ElementNameConstants;

namespace RdlMigration
{
    public interface IImportsClientWrapper
    {
        void PostImportWithFile(Stream file, string datasetDisplayName, ImportConflictHandlerMode? nameConflict);
        void PostImportWithFileInGroup(Guid groupId, Stream file, string datasetDisplayName, ImportConflictHandlerMode? nameConflict);
    }

    public interface IReportsClientWrapper
    {
        IReadOnlyList<Report> GetReports();
        IReadOnlyList<Report> GetReportsInGroup(Guid groupId);
    }

    public interface IGroupsClientWrapper
    {
        IReadOnlyList<Group> GetGroups();
    }

    internal sealed class ImportsClientAdapter : IImportsClientWrapper
    {
        private readonly ImportsClient _client;
        public ImportsClientAdapter(ImportsClient client) => _client = client;
        public void PostImportWithFile(Stream file, string datasetDisplayName, ImportConflictHandlerMode? nameConflict)
            => _client.PostImportWithFile(file, datasetDisplayName, nameConflict, null, null, null, null, default);
        public void PostImportWithFileInGroup(Guid groupId, Stream file, string datasetDisplayName, ImportConflictHandlerMode? nameConflict)
            => _client.PostImportWithFileInGroup(groupId, file, datasetDisplayName, nameConflict, null, null, null, null, default);
    }

    internal sealed class ReportsClientAdapter : IReportsClientWrapper
    {
        private readonly ReportsClient _client;
        public ReportsClientAdapter(ReportsClient client) => _client = client;
        public IReadOnlyList<Report> GetReports() => _client.GetReports(default).Value.Value;
        public IReadOnlyList<Report> GetReportsInGroup(Guid groupId) => _client.GetReportsInGroup(groupId, default).Value.Value;
    }

    internal sealed class GroupsClientAdapter : IGroupsClientWrapper
    {
        private readonly GroupsClient _client;
        public GroupsClientAdapter(GroupsClient client) => _client = client;
        public IReadOnlyList<Group> GetGroups() => _client.GetGroups(null, null, null, default).Value.Value;
    }

    /// <summary>
    /// The class of accessing the Power BI Api.
    /// </summary>
    public sealed class PowerBIClientWrapper
    {
        public string ClientId { get; set; }

        // the selected workspace. if null then means "My Workspace" is added.
        private Group workspace;

        private HashSet<string> workspaceReports = new HashSet<string>();

        private PowerBIClient client;
        private IImportsClientWrapper importClient;
        private IReportsClientWrapper reportsClient;
        private IGroupsClientWrapper groupsClient;

        public PowerBIClientWrapper(string workspaceName, string clientId)
        {
            this.ClientId = clientId;
            InitializeClients();
            GetWorkspaces(workspaceName);
        }

        public PowerBIClientWrapper(string workspaceName, string clientId, IImportsClientWrapper importClient, IReportsClientWrapper reportsClient, IGroupsClientWrapper groupsClient)
        {
            this.ClientId = clientId;
            this.importClient = importClient;
            this.reportsClient = reportsClient;
            this.groupsClient = groupsClient;
            GetWorkspaces(workspaceName);
        }

        /// <summary>
        /// Pops up the log-in window for user to log in with their Microsoft account.
        /// </summary>
        /// <returns> an Authentication result retrieved from the server.</returns>
        public AuthenticationResult DoInteractiveSignIn()
        {
            AuthenticationContext authenticationContext = new AuthenticationContext(PowerBIWrapperConstants.AuthorityUri, false, new TokenCache());
            
            AuthenticationResult userAuthnResult = authenticationContext.AcquireTokenAsync(
                PowerBIWrapperConstants.ResourceUrl,
                this.ClientId,
                new Uri(PowerBIWrapperConstants.RedirectUrl),
                new PlatformParameters(PromptBehavior.Auto)).Result;
            

            return userAuthnResult;
        }

        /// <summary>
        /// Upload the report file stream to default workspace under the logged in account that was set when
        /// constructing the class.
        /// </summary>
        /// <param name="fileName">The file name displayed after uploaded to the workspace.</param>
        /// <param name="file">the file stream itself.</param>
        /// <returns> true if success, false if conflict. </returns>
        public bool UploadRDL(string fileName, Stream file)
        {
            if (!ExistReport(fileName))
            {
                if (workspace == null)
                {
                    importClient.PostImportWithFile(file, fileName, ImportConflictHandlerMode.Abort);
                }
                else
                {
                    importClient.PostImportWithFileInGroup(workspace.Id, file, fileName, ImportConflictHandlerMode.Abort);
                }
                workspaceReports.Add(fileName);
                return true;
            }

            return false;
        }

        /// <summary>
        /// if the default workspace contains a specific report.
        /// </summary>
        /// <param name="reportName">the name of the report.</param>
        /// <returns>true if the report exists.</returns>
        public bool ExistReport(string reportName)
        {
            return workspaceReports.Contains(Path.GetFileNameWithoutExtension(reportName));
        }

        private void InitializeClients()
        {
            AuthenticationResult result = DoInteractiveSignIn();
            client = new PowerBIClient(result.AccessToken, new Uri(PowerBIWrapperConstants.PowerBiApiUri), null, null);

            importClient = new ImportsClientAdapter(client.Imports);
            reportsClient = new ReportsClientAdapter(client.Reports);
            groupsClient = new GroupsClientAdapter(client.Groups);
        }

        private Group GetWorkspaces(string workspaceName)
        {
        if (workspaceName == PowerBIWrapperConstants.MyWorkspace)
              
            {
                workspace = null;
                var reportNames = reportsClient.GetReports().Select(report => report.Name);
                workspaceReports = new HashSet<string>(reportNames);
                return null;
            }
            var workspaces = groupsClient.GetGroups();
            var groups = workspaces.Where(g => (g.Name == workspaceName));
            if (groups.Count() == 1)
            {
                workspace = groups.First();
                if (workspace.IsOnDedicatedCapacity == false)
                {
                    throw new Exception($"WORKSPACE {workspaceName} IS NOT A PREMIUM WORKSPACE. Only premium workspaces can upload reports");
                }
                var reportNames = reportsClient.GetReportsInGroup(workspace.Id).Select(report => report.Name);
                workspaceReports = new HashSet<string>(reportNames);
                return workspace;
            }
            else if (groups.Count() == 0)
            {
                throw new Exception($"WORKSPACE {workspaceName} NOT FOUND.  Please make sure it is a valid workspace");
            }
            else
            {
                throw new Exception($"MULTIPLE PREMIUM WORKSPACE {workspaceName} FOUND. This should not happen, make sure you have valid workspaces");
            }
        }
    }
}
