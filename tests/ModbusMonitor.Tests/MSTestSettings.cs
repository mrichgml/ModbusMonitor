// Keep Modbus/TCP loopback tests serial. Method-level parallelization races
// NModbus IP transaction IDs across in-process masters and flakes CI.
[assembly: Parallelize(Workers = 1, Scope = ExecutionScope.ClassLevel)]
