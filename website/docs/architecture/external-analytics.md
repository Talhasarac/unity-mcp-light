# External statistics

The adoption workflow reads aggregate repository statistics from GitHub and download counts from PyPI. It writes the results to the GitHub Actions run summary. Reading private repository traffic requires the optional `STATS_GITHUB_TOKEN` secret with administration read access.
