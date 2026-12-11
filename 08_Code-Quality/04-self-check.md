_Questions for the self-check:_

1. Which NFRs are affected by the code quality? What are the code quality metrics?
2. What are the goals of static code analysis? How many code analyzers can be used on a project?
3. How to ensure every team member will follow a style guide? How to apply style guide for the legacy projects?
4. Which are the pros and cons of the SonarQube analyzer? Think of a criterion to use it on a project?
5. What are the quality gates?

ANSWERS
1. Which NFRs are affected by code quality? What are the code quality metrics?
NFRs (Non-Functional Requirements) affected by code quality:
- Maintainability: Ease of modifying and fixing code.
- Performance: Efficient CPU, memory, and resource usage.
- Security: Protection against vulnerabilities.
- Reliability: Ability to operate without failures.
- Scalability: Ability to handle increasing workloads.
- Testability: Ease of writing and executing tests.

Code quality metrics:
- Code coverage: Percentage of code covered by tests.
- Cyclomatic complexity: Number of independent execution paths.
- Code duplication: Percentage of duplicated code.
- Code smells: Maintainability issues.
- Technical debt: Estimated effort required to fix quality issues.
- Bugs and vulnerabilities: Number and severity of detected problems.
- Maintainability index: Numerical indicator of code maintainability.

2. What are the goals of static code analysis? How many code analyzers can be used on a project?
Goals of static code analysis:
- Detect bugs without executing code.
- Identify security vulnerabilities.
- Enforce coding standards.
- Detect code smells and duplicated code.
- Improve maintainability and reliability.
- Reduce technical debt.

How many analyzers can be used?
Multiple analyzers can be used simultaneously in a .NET project. There is no fixed limit.

Examples:
- Roslyn Analyzers: Built-in .NET code analysis.
- StyleCop: Coding style enforcement.
- SonarQube: Code quality and security analysis.
- ReSharper: Code inspections and refactoring suggestions.

Multiple analyzers are not suggested. They might add additional time on analysis.

3. How to ensure every team member follows a style guide? How to apply it to legacy projects?
For new projects:
- Define coding conventions using .editorconfig.
- Enable Roslyn analyzers and StyleCop.
- Configure warnings as errors where appropriate.
- Integrate style checks into CI/CD pipelines.
- Enforce code reviews and pull request policies.
- Use dotnet format for automatic formatting.

For legacy projects:
- Introduce .editorconfig gradually.
- Apply formatting automatically where safe.
- Fix critical violations first.
- Suppress or baseline existing violations temporarily.
- Enforce stricter rules for new and modified code.
- Refactor legacy code incrementally.

It is not a good idea reformatting the entire legacy codebase at once because it creates large changes and merge conflicts.

4. What are the pros and cons of the SonarQube analyzer? What criteria determine whether to use it?
Pros:
- Detects bugs, vulnerabilities, and code smells.
- Measures code coverage, duplication, and technical debt.
- Integrates with CI/CD pipelines.
- Provides centralized code quality dashboards.
- Supports quality gates.
- Supports multiple programming languages.

Cons:
- Requires setup and maintenance.
- Some advanced features require paid editions.
- Can produce false positives.
- Adds analysis time to CI/CD pipelines.
- Requires developers to review and address findings.

Criteria for using SonarQube:
Consider:
- Project size: Particularly valuable for medium and large projects.
- Team size: Useful when multiple developers contribute.
- Project lifetime: More beneficial for long-term maintenance.
- Security requirements: Valuable for security-sensitive applications.
- CI/CD maturity: Easier to enforce quality automatically.
- Cost: Infrastructure and licensing must be justified.

Go with SonarQube for long-term, team-developed .NET applications where continuous quality monitoring is important. For small projects, built-in .NET analyzers might be sufficient.

5. What are quality gates?
Quality gates are predefined conditions that code must satisfy before it can proceed to the next development stage, such as merging or deployment.

Examples of quality gate conditions:
- Code coverage ≥ 80%.
- No new critical bugs.
- No new high-severity security vulnerabilities.
- Code duplication ≤ 3%.
- No new blocker issues.
- All required automated tests pass.

In SonarQube, a quality gate evaluates analysis results against configured thresholds.

- Passed: Code meets the required quality standards.
- Failed: Code violates one or more conditions.

A failed quality gate can block a pull request or deployment when integrated with CI/CD.
As a best practice we might apply strict quality gates to new code rather than requiring all existing technical debt to be resolved immediately.