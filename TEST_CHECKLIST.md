# Required local validation (NOT executed here)
- [ ] Unity 2022.3.62f3 resolves package 2.3.0-exp.3 and compiles with zero red errors.
- [ ] Generated scene opens and menu appears in Play.
- [ ] Solo works without Python; W/S/A/D, SPACE, R, ESC work.
- [ ] Car rests on road and cannot pass through walls/parked cars.
- [ ] All three layouts are navigable and can be parked manually.
- [ ] Five distinct collisions and timeout produce failure.
- [ ] Correct position + heading + stationary hold produce success.
- [ ] Results CSV appears with expected values.
- [ ] Fresh Python 3.9 x64 setup completes and pip check passes.
- [ ] Trainer connects with Play AFTER Listening; background focus does not freeze it.
- [ ] Observation count is 20 and action count 2 with no tensor warnings.
- [ ] Training steps/reward and Parking custom metrics appear in TensorBoard.
- [ ] Stop/export ONNX and import into Resources works.
- [ ] AI buttons unlock, inference runs with Python closed.
- [ ] Sequential challenge uses identical layout/start for player and AI.
- [ ] Compare at least 30 trials, record failures, no manual R during evaluation.
- [ ] Windows build runs on another machine with all build files included.

Known limitations: generated and not compiled in authoring environment; no
pretrained AI; one training car; fixed-layout gameplay; arcade physics; cosmetic
wheels; no gamepad UI navigation; no audio; physics/reward balancing needs local
testing. Lighting and UI appearance may vary by hardware/window aspect ratio.
