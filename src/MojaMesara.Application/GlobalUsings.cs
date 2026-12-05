// The dispatcher namespace (ForEach.Conduit.Dispatching) is not here on purpose: nothing in Application
// dispatches, and the build rejects an unused global using (IDE0005). Add it with the first type that needs it.
global using ForEach.Conduit;
global using ForEach.Conduit.Commands;
global using ForEach.Conduit.Queries;
