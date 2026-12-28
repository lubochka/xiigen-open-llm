# The neighbouring band and an honest separation of the reds

## The band run

The filter was taken VERBATIM from the common file of check bands, the group "Training, translation and preference-training chains outside the already taken groups"
(line 46, order 15). I did not change the common file of bands:
the name of the new check class contains the word `Translation`, so it gets into exactly this
one group by the already declared feature, and no new row is needed.

Counters of the band's results file:
    total=1952  executed=1916  passed=1900  failed=16  skipped=36  error=0
Duration: 2 minutes 55 seconds.

The verdict was read by the NAMES of the cases and by the counters, not by the "total" field: the "total" field
is self-referential and does not prove completeness of coverage.

## Sixteen reds, listed by name

1. ContinuousLearningModelServerCompositionTests.DisabledConfiguration_DoesNotReadLegalEvidenceVariables
2. ContinuousLearningModelServerCompositionTests.LegalTeacherAdmissionCapability_IsOpaqueAndUnavailableStartupFailsClosed
3. ContinuousLearningModelServerCompositionTests.ProductionTeacherClientAndModelServerOptions_HaveNoPublicCallerSurface
4. ContinuousLearningModelServerCompositionTests.RetainedDpoPolicyActivation_DisabledIsSuccessfulWithoutLease
5. ContinuousLearningModelServerCompositionTests.RetainedDpoPolicyActivation_ValidReturnsExactContinuationGatewayWithoutModelExecution
6. ContinuousLearningModelServerCompositionTests.RetainedDpoPolicyComposition_IsInternalAndProgramActivationUsesOnlyTheHostedGateway
7. ContinuousLearningRootTrainingSeedAuthorityTests.ActiveTraining_CanonicalBoundarySeed_IsAdmitted (value «0»)
8. ContinuousLearningRootTrainingSeedAuthorityTests.ActiveTraining_CanonicalBoundarySeed_IsAdmitted (value «18446744073709551615»)
9. ContinuousLearningRootTrainingSeedAuthorityTests.BindingSnapshot_PreservesSeedAndFingerprint_WithDefensiveModelCopies
10. ContinuousLearningRootTrainingSeedAuthorityTests.EqualInputsAcrossCultures_ProduceEqualSeedAndFingerprint
11. ContinuousLearningRootTrainingSeedAuthorityTests.InactiveTraining_MissingRootInitializationSeed_RemainsNullAuthority
12. CodeDocumentationPreparedBaselineTests.StartupApprovedTeachingDisclosure_FullFixedRecipientAndSyntheticProviderSeparation
13. ContinuousLearningBaseBootstrapToolTests.Tp1LiveLocalBundle_CreatesLoaderConsumablePreTrainingArtifactsWithoutPublicSecretLeak
14. ContinuousLearningBaseBootstrapToolTests.Tp1LiveLocalBundle_PrivateEnvironmentDrivesModelServerReadyFileReadinessWithoutTraining
15. TeachingRegistryPersistenceTests.ExecutableRestore_PublicDummyVerifierCannotMintOrEnter
16. ServerOwnedContinuousLearningFileAccessTests.LeaseAndActivationSurface_RemainsInternalAndHasNoPublicExecutionApi

## Which of them are mine: measured, not inferred

A conclusion "they are not mine" based on the area is not enough, so the separation was MEASURED. Both of my new files
were temporarily removed from the tree, the tree was rebuilt without errors, and the same classes were run again.

Result of the run WITHOUT my edit: 16 failed, 255 passed, 7 skipped, 278 in total.

Comparison of the name sets:
    reds WITH my edit          : 16
    reds WITHOUT my edit       : 16
    the sets match             : yes
    reds only WITH my edit (that is, mine): NOT A SINGLE ONE
    reds only WITHOUT my edit             : none

Conclusion: all sixteen were red BEFORE my edit. There are zero reds of mine.

The causes of the reds, read from the results file, lie in the areas of continuous learning,
the model server, the training registry and disclosure at startup: an unresolved exact boundary of the method
`DesignConversionRetainedDpoPolicyBaseComposition.CreateInactiveProviderAsync`, an empty
`ContinuousLearningDeferredCompositionPlan`, "Enabled versus Invalid" for the training
seed, reading beyond the switches in a disabled build, and `ONE_LESSON_TEACHING_ORIGINAL_OVERLAP`.
None of them concerns translation, the ordinary flow or the new handler.

After the restoration the files came back byte for byte (the same sizes: 39827 and 54698), the tree was built
without errors, and the run of the new checks together with the CURRENT checks of correction delivery gave
23 passed, 0 failed. So the three existing explicit creations of the delivery adapter in the
current check file are not broken.
