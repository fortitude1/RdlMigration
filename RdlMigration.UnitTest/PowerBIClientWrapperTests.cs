// Copyright (c) 2019 Microsoft Corporation. All Rights Reserved.
// Licensed under the MIT License (MIT)

using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.PowerBI.Api.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace RdlMigration.UnitTest
{
    [TestClass]
    public class PowerBIClientWrapperTests
    {
        [TestMethod]
        public void TestClient_SpecificWorkspace()
        {
            var sut = CreateMockOperations("testWorkspace");
            Assert.IsTrue(sut.UploadRDL(String.Empty, new MemoryStream()));
        }

        [TestMethod]
        public void TestClient_MyWorkspace()
        {
            var sut = CreateMockOperations("My Workspace");
            Assert.IsTrue(sut.UploadRDL(String.Empty, new MemoryStream()));
        }

        [TestMethod]
        public void TestClient_NoWorkspaceFound()
        {
            var workspaceName = "Workspace";
              try
            {
                var sut = CreateMockOperations(workspaceName);
            }
            catch (Exception e)
            {
                Assert.IsTrue(e.Message == $"WORKSPACE {workspaceName} NOT FOUND.  Please make sure it is a valid workspace");
            }
        }

        [TestMethod]
        public void TestClient_NotPremiumWorkspace()
        {
            var workspaceName = "NonPremiumWorkspace";
            try
            {
                var sut = CreateMockOperations(workspaceName);
            }
            catch (Exception e)
            {
                Assert.IsTrue(e.Message == $"WORKSPACE {workspaceName} IS NOT A PREMIUM WORKSPACE. Only premium workspaces can upload reports");
            }
        }

        private PowerBIClientWrapper CreateMockOperations(string workspaceName)
        {
            var groupList = new List<Group>
            {
                new Group(Guid.Empty) { Name = "testWorkspace" },
                new Group(Guid.Empty) { Name = "NonPremiumWorkspace", IsOnDedicatedCapacity = false }
            };

            var importClientOutput = Mock.Of<IImportsClientWrapper>();
            var reportClientOutput = Mock.Of<IReportsClientWrapper>(p =>
                p.GetReports() == (IReadOnlyList<Report>)new List<Report>() &&
                p.GetReportsInGroup(It.IsAny<Guid>()) == (IReadOnlyList<Report>)new List<Report>());
            var groupsClientOutput = Mock.Of<IGroupsClientWrapper>(p =>
                p.GetGroups() == (IReadOnlyList<Group>)groupList);

            return new PowerBIClientWrapper(workspaceName, String.Empty, importClientOutput, reportClientOutput, groupsClientOutput);
        }
    }
}
