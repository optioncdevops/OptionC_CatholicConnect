import { z } from 'zod'

/** The one-time code of a CFR launch: present and not blank (the API checks it with CFR and is authoritative). */
export const launchCodeSchema = z.string().trim().min(1)

/** True when the launch address carries a code worth sending to the API. */
export const isLaunchCode = (code: string | null): code is string => launchCodeSchema.safeParse(code).success
