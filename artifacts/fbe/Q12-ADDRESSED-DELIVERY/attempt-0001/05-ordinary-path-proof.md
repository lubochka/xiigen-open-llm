# Proof: the output went by the ORDINARY path, not by a direct call to the coordinator

## 1. The check calls the flow, not the coordinator

All mentions of the addressed-correction coordinator in the check file:
```
229:        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);
```

There is not a single ApplyAsync call on the coordinator in the check (match count):
```
coordinator.ApplyAsync -> 0
```

The answer output goes through a call to the flow:
```
251:            var created = factory.Create(new LogicalFlowFactoryRequest(
260:            var flow = Assert.IsType<GeneratedCapabilityFlow>(created.Value!);
264:            var served = await flow.ExecuteAsync(new LogicalFlowRequest<string>(
```

## 2. The output record physically lives in the product, at the output point

The flag answered_delivery_recorded can be set only by the ordinary output point:
```
18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:7693:            metrics["answered_delivery_recorded"] = recorded.IsSuccess.ToString();
18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:7697:                metrics["answered_delivery_owner_id"] = recorded.Value.Owner.UnitId;
Tests/ExperimentFixes/Q12AnsweredDeliveryCorrectionTests.cs:274:            Assert.Equal(bool.TrueString, served.Value!.Metrics["answered_delivery_recorded"]);
Tests/ExperimentFixes/Q12AnsweredDeliveryCorrectionTests.cs:277:            Assert.Equal("U2", served.Value.Metrics["answered_delivery_owner_id"]);
Tests/ExperimentFixes/Q12AnsweredDeliveryCorrectionTests.cs:325:                selectedOwnerId: served.Value.Metrics["answered_delivery_owner_id"],
```
