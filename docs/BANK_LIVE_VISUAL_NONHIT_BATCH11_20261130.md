# MathSuper — non-hit visual audit batch 11 (2026-11-30)

Read-only Aiven query: first 60 bilingual stems outside original visual keyword hits after ID 1641, ordered ID. First 1642, last 1709. Individual stem-level visual triage only.

- Required: 1698 (vector parallelogram; show two adjacent vectors, not calculated area).
- Helpful: 1642, 1643, 1644, 1645, 1646, 1648, 1650, 1651, 1653, 1654, 1655, 1656, 1658, 1660, 1662, 1663, 1664, 1665, 1666, 1667, 1668, 1669, 1670, 1671, 1672, 1675, 1676, 1678, 1680, 1682, 1683, 1684, 1686, 1687, 1688, 1689, 1690, 1691, 1692, 1693, 1694, 1695, 1697, 1699, 1700, 1701, 1703, 1705, 1707, 1709. Series, logic, place value, probability, vector geometry, optimization and grouping. Use solution-only visual when calculated extremum, probability outcome or vector result would be revealed by prompt illustration; no extraneous pictures.
- Text sufficient: 1647, 1649, 1652, 1673, 1674, 1679, 1681, 1704, 1708.
- Confirmed same mathematical task: 857 and 1697 both ask Euclidean distance between (1,2) and (7,10), with correct answer 10. Original choices and source guards inspected; distractors differ. Treat as a semantic duplicate candidate pending scope and student-progress review; never delete automatically. 1650 is also a likely equivalent-task pair with 446 (De Morgan's law); compare original choices and scope before deciding. 1658 and 1687 marked keys independently verified as 1/10 and 4/25 under uniform random selection; recommend explicit random-selection wording. 1683/1688 and related coin toss items require appropriate independence assumptions. No production edits.

Counts: 60 additional, 1 required, 50 helpful, 9 text sufficient. Cumulative 298 original hits +640 non-hits =938/1617 (58.0%) stem-level triage. Remaining 679; next non-hit cursor >1709. Priority pool 74 (73+1). New source-locked scene for 1698 in VISUAL_VECTOR_PARALLELOGRAM_PILOT_20261130.json @ dbd73f1175b36ff9d3d0e2bc11db3a176539709a. Four original options captured; determinant absolute value 5 confirmed. Total 66/74 supported scenes prepared, eight color-dependent specifications remain blocked. New scene not yet in CI.

PR #249 head f3fa98a242e70ac45d947961e76dc5c511ed335e: all five workflows passed. Actual policy smoke run 46438240492 job 141915932634 confirms 65 offline pilot scenes persisted and exported into 260 bilingual PDF/Word documents. These tests are storage serialization and document export tests, not live database imports, actual learner UI or rendered visual inspection.

No production writes, merge, deployment, unrelated UI changes or automatic deletions. Visual QA, color support and comprehensive mathematical/editorial review remain outstanding.
