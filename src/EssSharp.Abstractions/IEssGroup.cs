using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary />
    public interface IEssGroup : IEssObject
    {
        /// <summary>
        /// Returns the Server associated with the group
        /// </summary>
        public IEssServer Server { get; }

        /// <summary>
        /// Returns the description of the group. The server leaves the description out of its list of groups, so it is null
        /// for a group from <see cref="IEssServer.GetGroups()"/>; get the group with <see cref="IEssServer.GetGroup(string)"/> to see it.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Returns the groups in this Group
        /// </summary>
        public List<string> GroupNames { get; }

        /// <summary>
        /// Returns the role of this group
        /// </summary>
        public EssServerRole Role { get; }

        /// <summary>
        /// Adds a group or groups by id to a group.
        /// </summary>
        /// <param name="groupIds"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public List<IEssGroup> AddGroups( List<string> groupIds );
        
        /// <summary>
        /// Asynchronously adds a group or groups by id to a group.
        /// </summary>
        /// <param name="groupIds"></param>
        /// <param name="cancellationToken"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public Task<List<IEssGroup>> AddGroupsAsync( List<string> groupIds, CancellationToken cancellationToken = default );

        /// <summary>
        /// Add user or users by id to group.
        /// </summary>
        /// <param name="userIds"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public List<IEssUser> AddUsers( List<string> userIds );

        /// <summary>
        /// Asynchronously add user by id to group.
        /// </summary>
        /// <param name="userIds"></param>
        /// <param name="cancellationToken"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public Task<List<IEssUser>> AddUsersAsync( List<string> userIds, CancellationToken cancellationToken = default );

        /// <summary>
        /// Edits the groups name, role, or description.
        /// </summary>
        /// <param name="role"></param>
        /// <param name="description"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public IEssGroup Edit( EssServerRole? role = null, string description = null );

        /// <summary>
        /// Asynchronously edits the groups role or description.
        /// </summary>
        /// <param name="role"></param>
        /// <param name="description"></param>
        /// <param name="cancellationToken"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public Task<IEssGroup> EditAsync( EssServerRole? role = null, string description = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Delete group.
        /// </summary>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public void Delete();

        /// <summary>
        /// Asynchronously delete group.
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of <see cref="IEssUser"/> objects.
        /// </summary>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public List<IEssUser> GetUsers();

        /// <summary>
        /// Returns a list of <see cref="IEssUser"/> objects.
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public Task<List<IEssUser>> GetUsersAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Get child groups of a parent Group
        /// </summary>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public List<IEssGroup> GetGroups();

        /// <summary>
        /// Gets child groups of a parent group
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public Task<List<IEssGroup>> GetGroupsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Remove group or groups from group.
        /// </summary>
        /// <param name="groupIds"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public void RemoveGroups( List<string> groupIds );

        /// <summary>
        /// Asynchronously remove group or groups from group.
        /// </summary>
        /// <param name="groupIds"></param>
        /// <param name="cancellationToken"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public Task RemoveGroupsAsync( List<string> groupIds, CancellationToken cancellationToken = default );

        /// <summary>
        /// Remove a user or users from group.
        /// </summary>
        /// <param name="userIds"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public void RemoveUsers( List<string> userIds );

        /// <summary>
        /// Asynchronously remove a user or users from group.
        /// </summary>
        /// <param name="userIds"></param>
        /// <param name="cancellationToken"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public Task RemoveUsersAsync( List<string> userIds, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the members of the group, its users and its groups together.
        /// </summary>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public EssGroupMembers GetMembers();

        /// <summary>
        /// Asynchronously returns the members of the group, its users and its groups together.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public Task<EssGroupMembers> GetMembersAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the links that the server gives for the members of the group, one to its users and one to its groups.
        /// </summary>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>
        /// The server encodes the slashes of the paths in these links, so they do not work as they are given. <see cref="GetMembers"/>
        /// gets the members themselves. The server answers with links for a group that does not exist too.
        /// </remarks>
        public List<EssLink> GetMemberLinks();

        /// <summary>
        /// Asynchronously gets the links that the server gives for the members of the group, one to its users and one to its groups.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>
        /// The server encodes the slashes of the paths in these links, so they do not work as they are given. <see cref="GetMembersAsync"/>
        /// gets the members themselves. The server answers with links for a group that does not exist too.
        /// </remarks>
        public Task<List<EssLink>> GetMemberLinksAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns what the group holds in one application: its roles, and its filters and scripts by cube.
        /// </summary>
        /// <param name="applicationName">The name of the application.</param>
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        public EssApplicationProvisioning GetApplicationProvisioningReport( string applicationName );

        /// <summary>
        /// Asynchronously returns what the group holds in one application: its roles, and its filters and scripts by cube.
        /// </summary>
        /// <param name="applicationName">The name of the application.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        public Task<EssApplicationProvisioning> GetApplicationProvisioningReportAsync( string applicationName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns what the group holds in each application.
        /// </summary>
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        /// <remarks>For a user who is not a service administrator the server answers with an empty report instead of refusing, so an empty report does not show that nothing is provisioned.</remarks>
        public List<EssApplicationProvisioning> GetApplicationProvisioningReports();

        /// <summary>
        /// Asynchronously returns what the group holds in each application.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        /// <remarks>For a user who is not a service administrator the server answers with an empty report instead of refusing, so an empty report does not show that nothing is provisioned.</remarks>
        public Task<List<EssApplicationProvisioning>> GetApplicationProvisioningReportsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the filters the group holds in an application, by cube.
        /// </summary>
        /// <param name="applicationName">The name of the application.</param>
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        public List<EssDatabaseProvisioning> GetProvisionedFilters( string applicationName );

        /// <summary>
        /// Asynchronously returns the filters the group holds in an application, by cube.
        /// </summary>
        /// <param name="applicationName">The name of the application.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        public Task<List<EssDatabaseProvisioning>> GetProvisionedFiltersAsync( string applicationName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the application roles the group holds in an application.
        /// </summary>
        /// <param name="applicationName">The name of the application.</param>
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        public List<EssProvisionedItem> GetProvisionedRoles( string applicationName );

        /// <summary>
        /// Asynchronously returns the application roles the group holds in an application.
        /// </summary>
        /// <param name="applicationName">The name of the application.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        public Task<List<EssProvisionedItem>> GetProvisionedRolesAsync( string applicationName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the calculation scripts the group holds in an application, by cube.
        /// </summary>
        /// <param name="applicationName">The name of the application.</param>
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        public List<EssDatabaseProvisioning> GetProvisionedScripts( string applicationName );

        /// <summary>
        /// Asynchronously returns the calculation scripts the group holds in an application, by cube.
        /// </summary>
        /// <param name="applicationName">The name of the application.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        public Task<List<EssDatabaseProvisioning>> GetProvisionedScriptsAsync( string applicationName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the group's provisioning report: the service roles it holds, and what it holds in each application.
        /// </summary>
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        /// <remarks>For a user who is not a service administrator the server answers with an empty report instead of refusing, so an empty report does not show that nothing is provisioned.</remarks>
        public EssProvisioningReport GetProvisioningReport();

        /// <summary>
        /// Asynchronously returns the group's provisioning report: the service roles it holds, and what it holds in each application.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support provisioning reports (<see cref="EssFeature.ProvisioningReports"/>).</exception>
        /// <remarks>For a user who is not a service administrator the server answers with an empty report instead of refusing, so an empty report does not show that nothing is provisioned.</remarks>
        public Task<EssProvisioningReport> GetProvisioningReportAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the service role the group holds directly, or null when the group holds none.
        /// </summary>
        /// <exception cref="NotSupportedException">The server does not support service role provisioning (<see cref="EssFeature.ServiceRoleProvisioning"/>).</exception>
        public EssServerRole? GetServiceRole();

        /// <summary>
        /// Asynchronously returns the service role the group holds directly, or null when the group holds none.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support service role provisioning (<see cref="EssFeature.ServiceRoleProvisioning"/>).</exception>
        public Task<EssServerRole?> GetServiceRoleAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Removes the service role the group holds directly.
        /// </summary>
        /// <exception cref="NotSupportedException">The server does not support service role provisioning (<see cref="EssFeature.ServiceRoleProvisioning"/>).</exception>
        /// <remarks>Takes service administrator privilege.</remarks>
        public void RemoveServiceRole();

        /// <summary>
        /// Asynchronously removes the service role the group holds directly.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support service role provisioning (<see cref="EssFeature.ServiceRoleProvisioning"/>).</exception>
        /// <remarks>Takes service administrator privilege.</remarks>
        public Task RemoveServiceRoleAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gives the group the given service role, in place of any it holds directly. Its users hold the role through it.
        /// </summary>
        /// <param name="role">The service role.</param>
        /// <exception cref="NotSupportedException">The server does not support service role provisioning (<see cref="EssFeature.ServiceRoleProvisioning"/>).</exception>
        /// <remarks>
        /// Unlike <see cref="Edit"/>, this works on a server in Identity Cloud mode, where the groups live in the identity service and
        /// only their roles are provisioned on the server. Takes service administrator privilege.
        /// </remarks>
        public void SetServiceRole( EssServerRole role );

        /// <summary>
        /// Asynchronously gives the group the given service role, in place of any it holds directly. Its users hold the role through it.
        /// </summary>
        /// <param name="role">The service role.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support service role provisioning (<see cref="EssFeature.ServiceRoleProvisioning"/>).</exception>
        /// <remarks>
        /// Unlike <see cref="EditAsync"/>, this works on a server in Identity Cloud mode, where the groups live in the identity service and
        /// only their roles are provisioned on the server. Takes service administrator privilege.
        /// </remarks>
        public Task SetServiceRoleAsync( EssServerRole role, CancellationToken cancellationToken = default );
    }
}
