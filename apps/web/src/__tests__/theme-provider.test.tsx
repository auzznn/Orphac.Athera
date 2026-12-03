import { render, screen, waitFor } from "@testing-library/react";
import { beforeEach, expect, it } from "vitest";
import { ThemeProvider, useTheme } from "@/lib/theme/ThemeProvider";

function ThemeLabel() {
  const { theme } = useTheme();
  return <p>{theme}</p>;
}

beforeEach(() => {
  window.localStorage.removeItem("athera.theme");
  delete document.documentElement.dataset.theme;
});

it("defaults to light and sets the document theme without a saved preference", async () => {
  render(
    <ThemeProvider>
      <ThemeLabel />
    </ThemeProvider>,
  );

  expect(screen.getByText("light")).toBeInTheDocument();
  expect(window.localStorage.getItem("athera.theme")).toBeNull();
  await waitFor(() => expect(document.documentElement).toHaveAttribute("data-theme", "light"));
});

it("applies a saved dark theme to the document", async () => {
  window.localStorage.setItem("athera.theme", "dark");

  render(
    <ThemeProvider>
      <ThemeLabel />
    </ThemeProvider>,
  );

  expect(screen.getByText("dark")).toBeInTheDocument();
  await waitFor(() => expect(document.documentElement).toHaveAttribute("data-theme", "dark"));
});
