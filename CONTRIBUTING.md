# Contributing to MM Stats

Use the framework in your own project or pick an open issue. For a bug, include your Unity and package versions, the shortest steps that reproduce it, and the expected and actual results. If a roll matters, include the die size, exact face and relevant stat values. Share new use cases and independent ports in Discussions.

## Build and test

1. Fork this repository, clone your fork, and create a branch for the change.
2. In a project opened with Unity 6000.6.9f1, choose **Window → Package Manager → + → Install package from disk…** and select your clone’s `package.json`. Unity compiles the package.
3. Reproduce the behavior in a small script or an Edit Mode test in your own project. For dice and damage, pass explicit faces so the results can be repeated.

## Open a pull request

Describe what changes for users, link the issue if there is one, and include the checks you ran. Include a small reproduction for calculation or lifecycle fixes. Open a discussion before changing a public API, a formula, or how sources stack so the maintainer can review the effect on existing projects.

Keep the package independent of game-specific assets and categories. Preserve Unity `.meta` files for added or moved assets. Submit only material you have permission to contribute under the MIT license, and include any required attribution.

The maintainer reviews correctness, compatibility, and whether the change fits the project. If your contribution is incorporated, we’ll ask how you would like to be credited. You are welcome to maintain an independent fork or engine port without submitting it upstream. [MIT license](LICENSE)
