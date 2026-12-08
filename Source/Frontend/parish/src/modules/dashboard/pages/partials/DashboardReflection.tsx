import { Stack, Text } from '@app/components/layout'

/**
 * The daily reflection. No verified source exists yet (not the liturgy calendar row, not the Catholic Content widget, not the Parish API), so nothing is written here: the part says briefly that no
 * reflection is available, instead of disappearing or showing invented text. It becomes the real part when the owner approves a source (`Doc/Frontend/DashboardSpiritualPhase2.md`).
 */
export function DashboardReflection() {
  //#region Render
  return (
    <Stack as="section" id="blockDashboardReflection" aria-label="Daily reflection" gap={1}>
      <Text weight="semibold">Daily Reflection</Text>
      <Text id="txtDashboardReflectionEmpty" tone="muted">No daily reflection is available yet.</Text>
    </Stack>
  )
  //#endregion
}
