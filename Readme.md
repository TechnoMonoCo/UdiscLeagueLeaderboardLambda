# How to Build For AWS Deployment
1) Run the following command in the root of the repo:

`dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true`

2) Open the folder containing the build
`./bin/Release/net8.0/linux-x64/publish/`

3) Change the name of `UDiscLeagueFetcher` file (no extensions) to `bootstrap`

4) Select all files and package to a `zip`

5) Open your Lambda and upload the zip file

# Endpoints and How To Use Them
There are 4 endpoints, with one main one to pull all of the data for a given league's year:
* GetLeagueLeaderboard
* GetEventName
* GetEventCsv
* GetEvents

Once you have an API Gateway set up to hit the lambda with the following query parameters (case sensitive)...
* Endpoint (required)
* League
* Year
* EventUrl
... you can use them in the following way:

* GetLeagueLeaderboard
  * Your bread and butter endpoint
  * Requires a `League` and `Year`
  * `League` is the end of the UDisc URL
    * EX: If your URL is `https://udisc.com/leagues/My-Awesome-League-<extra characters>`, your value for `League` would be `My-Awesome-League-<extra characters>`
  * Returns a JSON serialized `LeagueLeaderboard`
* GetEventName
  * Requires an `EventUrl`
  * Returns the human-readable string name of the event
* GetEventCsv
  * Requires an `EventUrl`
  * Returns a CSV string of the event leaderboard
* GetEvents
  * Requires a `Year` and `League`
  * Returns a list of event URLs for the year of that league

# Things of Note
* There is a built in "cache" of the requests that lives as long as the Lambda recieves a request within 5 minutes of the last one
  * This saves on compute time, and thus AWS cost
* I recommend setting the allowed RAM to the Lambda to about 1.5gb
  * This provided the least GB-seconds per request overall
  * Lambda is weird with it's cost as it isn't how much RAM it uses, but how much RAM is used over a period of execution. By increasing the RAM, it can reduce execution time, leading to better GB-seconds overall.
* Most use cases will revolve around the `GetLeagueLeaderboard` endpoint, as it collects all of the data that the other endpoints give.
* You can use the HTML files for a guide on how to make a leaderboard dashboard.