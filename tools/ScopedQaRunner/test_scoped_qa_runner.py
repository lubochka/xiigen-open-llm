"""Entry-point regression controls; no native test host or model is started."""
import contextlib
from datetime import datetime, timezone
import importlib.util
import io
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest import mock


ROOT = Path(__file__).resolve().parents[2]
RUNNER = Path(__file__).with_name("scoped_qa_runner.py")
FQN = "LlmFromScratch.Tests.Example.Control"


class DiscoveryGuardControls(unittest.TestCase):
    def test_deadline_exhausted_during_preparation_refuses_before_spawn(self):
        spec = importlib.util.spec_from_file_location("scoped_qa_runner", RUNNER)
        runner = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(runner)
        with tempfile.TemporaryDirectory(prefix="xiigen-deadline-control-") as directory:
            root = Path(directory)
            (root / "required.json").write_text(json.dumps([FQN]), encoding="utf-8")
            binding = root / "binding.txt"
            binding.write_text("unchanged build input", encoding="utf-8")
            entry = {"path": binding.name, "sha256": runner.fingerprint(binding)["sha256"]}
            for name, key in [("sources.json", "inputs"), ("assemblies.json", "assemblies")]:
                (root / name).write_text(json.dumps({key: [entry]}), encoding="utf-8")
            evidence = root / "evidence"
            command = [str(RUNNER), "discover", "--repo", str(root),
                       "--required", str(root / "required.json"), "--evidence", str(evidence),
                       "--sources", str(root / "sources.json"),
                       "--assemblies", str(root / "assemblies.json"), "--owner", "deadline-control",
                       "--deadline", "2026-11-26T00:00:01Z"]
            with mock.patch.object(runner, "datetime", wraps=datetime) as clock, \
                    mock.patch.object(runner.subprocess, "check_output") as metadata, \
                    mock.patch.object(runner.subprocess, "Popen") as launch, \
                    mock.patch.object(sys, "argv", command), \
                    contextlib.redirect_stderr(io.StringIO()) as errors:
                clock.now.return_value = datetime(2026, 11, 26, tzinfo=timezone.utc)

                def finish_metadata(*args, **kwargs):
                    clock.now.return_value = datetime(2026, 11, 26, 0, 0, 2, tzinfo=timezone.utc)
                    return "synthetic-source-head\n"

                metadata.side_effect = finish_metadata
                launch.return_value.pid = 12345
                launch.return_value.poll.return_value = None
                code = runner.main()
                launch.assert_not_called()
                metadata.assert_called_once()
                self.assertEqual(code, 1)
                self.assertIn("DISCOVERY_FAILED: Discovery deadline expired before process start",
                              errors.getvalue())
                self.assertTrue((evidence / "invocation.json").is_file())
                self.assertFalse((evidence / "process.json").exists())
                self.assertFalse((evidence / "unresolved.json").exists())

    def invoke(self, console, diagnostic="", code="0", terminal=True):
        with tempfile.TemporaryDirectory(prefix="xiigen-discovery-control-") as directory:
            root = Path(directory)
            for name, value in [("console", console), ("diag", diagnostic),
                                ("exit", code), ("required.json", json.dumps([FQN]))]:
                (root / name).write_text(value, encoding="utf-8")
            command = [sys.executable, "-B", str(RUNNER), "validate-discovery",
                       "--console", str(root / "console"), "--diag", str(root / "diag"),
                       "--exit-file", str(root / "exit"), "--required", str(root / "required.json"),
                       "--output", str(root / "receipt.json")]
            if terminal:
                command.append("--terminal")
            result = subprocess.run(command, capture_output=True, text=True, timeout=10)
            return result.returncode, json.loads((root / "receipt.json").read_text())

    def test_synthetic_success_is_only_discovery_not_native_test_pass(self):
        code, result = self.invoke("The following Tests are available:\n    " + FQN)
        self.assertEqual((code, result["verdict"], result["nativeTestsExecuted"]),
                         (0, "DISCOVERY_PASSED", 0))

    def test_saved_r02_false_zero_is_rejected_by_live_entrypoint(self):
        saved = ROOT / "qa-results/sft-card21-20261126-r02"
        with tempfile.TemporaryDirectory(prefix="xiigen-r02-guard-") as directory:
            output = Path(directory) / "receipt.json"
            command = [sys.executable, "-B", str(RUNNER), "validate-discovery",
                       "--console", str(saved / "discovery.console.txt"),
                       "--exit-file", str(saved / "discovery.exit.txt"),
                       "--required", str(saved / "required-tests.json"),
                       "--diag", str(saved / "discovery.diag.log"),
                       "--diag", str(saved / "discovery.diag.host.26-11-26_09-37-06_66391_5.log"),
                       "--terminal", "--output", str(output)]
            process = subprocess.run(command, capture_output=True, text=True, timeout=10)
            receipt = json.loads(output.read_text())
            self.assertEqual((process.returncode, receipt["processExit"]), (1, 0))
            self.assertEqual(len(receipt["missing"]), 5)
            self.assertTrue(receipt["fatalEvidence"])

    def test_fatal_or_abort_overrides_present_name_and_zero_exit(self):
        for diagnostic in ["Aborted: True", "Aborted = True", "TotalTests: -1",
                           '{"IsAborted":true}', '{"TotalTests":-1}',
                           "TestPlatformException: failed", "TpTrace Error: fatal"]:
            with self.subTest(diagnostic=diagnostic):
                self.assertEqual(self.invoke(FQN, diagnostic)[0], 1)

    def test_echoed_filter_substring_and_diagnostic_name_are_not_discovery(self):
        for console in ["FullyQualifiedName=" + FQN, FQN + "Extra", ""]:
            with self.subTest(console=console):
                self.assertEqual(self.invoke(console, "diagnostic mentions " + FQN)[0], 1)

    def test_nonzero_or_unknown_exit_or_nonterminal_never_passes(self):
        self.assertEqual(self.invoke(FQN, code="7")[0], 1)
        self.assertEqual(self.invoke(FQN, code="UNKNOWN")[0], 1)
        self.assertEqual(self.invoke(FQN, terminal=False)[0], 1)


if __name__ == "__main__":
    unittest.main(verbosity=2)
