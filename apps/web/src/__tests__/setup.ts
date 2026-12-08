import "@testing-library/jest-dom/vitest";
import { configure } from "@testing-library/react";

// Parallel workers contend on jsdom; give async queries slack beyond the 1s default.
configure({ asyncUtilTimeout: 4000 });
import { beforeEach } from "vitest";

beforeEach(() => {
  if (typeof window !== "undefined") {
    window.localStorage.setItem("athera.locale", "id-ID");
  }
});
