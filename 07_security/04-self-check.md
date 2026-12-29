_Questions for the self-check:_

1. What is the difference between authentication and authorization? 
2. What authorization approaches can you list? What is role-based access control? 
3. What exactly is Identity Management (Identity and Access Management)? 
4. What authentication/authorization protocols do you know? What is the difference between OAuth & OpenID? 
5. What is Authentication/Authorization Token. What is JWT token? What other approaches except authentication/authorization, can we use with security token? 
6. What is Single Sign-On (SSO)? Name the steps to implement SSO. What are the benefits of SSO? 
7. What is the difference between Two-Factor Authentication and Multi-Factor Authentication? 
8. Which of the OAuth flows can be used for user (customer) and which for client (server) authentication? 

ANSWERS

1. What is the difference between Authentication and Authorization?
Authentication (AuthN): Verifies who you are. Example: Logging in with a username and password.
Authorization (AuthZ): Determines what you are allowed to do. Example: Only administrators can delete users.

2. What authorization approaches can you list? What is Role-Based Access Control?
- Role-Based Access Control (RBAC): Permissions are assigned based on user roles (Admin, User, Manager).
- Claim-Based Authorization: Permissions depend on claims associated with a user.
- Policy-Based Authorization: Access is controlled by predefined policies and requirements.
- Attribute-Based Access Control (ABAC): Access depends on attributes such as department, location, or resource ownership.
- Resource-Based Authorization: Permissions depend on the specific resource being accessed.

3. Identity and Access Management (IAM) is a framework for managing digital identities and controlling access to applications and resources.
Main responsibilities:
- User registration and identity management
- Authentication and authorization
- Role and permission management
- Password management and MFA
- Single Sign-On (SSO)
- User provisioning and deactivation


4. What authentication/authorization protocols do you know? What is the difference between OAuth and OpenID?
Common protocols:
- OAuth 2.0: Authorization framework for delegated access.
- OpenID Connect (OIDC): Authentication protocol built on OAuth 2.0.
- SAML 2.0: XML-based authentication and SSO protocol.
- Kerberos: Ticket-based authentication protocol.
- LDAP: Directory access protocol, often used in authentication systems.

OAuth 2.0 vs OpenID Connect:
OAuth 2.0
- Primarily authorization
- Grants access to resources
- Uses access tokens

OpenID Connect
- Authentication
- Verifies user identity
- Uses ID tokens and often access tokens

5. What is an Authentication/Authorization Token? What is JWT?

A security token is a credential issued by a trusted authority that represents identity or permissions.

Common token types:
- Access Token: Used to access protected APIs.
- ID Token: Contains information about the authenticated user.
- Refresh Token: Used to obtain new access tokens without requiring another login.

JWT (JSON Web Token) is a compact token format consisting of three parts:
- Header: Specifies token type and signing algorithm.
- Payload: Contains claims such as user ID, roles, and expiration.
- Signature: Helps verify integrity and authenticity.

JWT payloads are encoded, not encrypted by default.

6. What is Single Sign-On (SSO)? Implementation steps and benefits

Single Sign-On (SSO) allows users to authenticate once and access multiple applications without signing in separately to each application.

Steps to implement SSO in ASP.NET Core
- Choose an Identity Provider (IdP), such as Microsoft Entra ID or Keycloak.
- Register the ASP.NET Core application with the IdP.
- Configure OpenID Connect authentication.
- Configure client ID, client secret (if applicable), and redirect URI.
- Redirect unauthenticated users to the IdP.
- Validate the authentication response and establish an application session.
- Configure authorization policies for protected resources.

Benefits:
- Improved user experience
- Fewer passwords to remember
- Centralized identity management
- Easier access control
- Simplified user onboarding and offboarding
- Better integration with MFA

7. Difference between Two-Factor Authentication and Multi-Factor Authentication
- Two-Factor Authentication (2FA): Requires exactly two authentication factors from different categories.
- Multi-Factor Authentication (MFA): Requires two or more authentication factors from different categories.

Common factor categories:
- Knowledge: Something you know (password, PIN).
- Possession: Something you have (phone, security key).
- Inherence: Something you are (fingerprint, facial recognition).

Examples:
Password + SMS code = 2FA and MFA.
Password + security key + fingerprint = MFA.

2FA is a specific type of MFA.

8. Which OAuth flows are used for user (customer) and client (server) authentication?
User (Customer) Authentication
-Use OpenID Connect with Authorization Code Flow + PKCE.
Typical process:
- User opens the application.
- Application redirects to the Identity Provider.
- User authenticates.
- Identity Provider returns an authorization code.
- Application exchanges the code for tokens.
- Application validates the ID token and establishes the user session.
- Client (Server-to-Server) Authentication

Use OAuth 2.0 Client Credentials Flow.
Typical process:
- Service A authenticates to the authorization server using its client credentials.
- Authorization server issues an access token.
- Service A sends the token to Service B.
- Service B validates the token and checks permissions.