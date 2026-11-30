import type { MenuEntry, SessionUser } from '@app/types/session'
import { useSession } from '@app/stores/sessionStore'
import { menuOf, sessionUserOf, signInAccounts, type Account } from '../access'
import { TODAY } from '../clock'
import { db } from '../db'
import type { SeminaryType } from '../model'
import { ok, refuse } from '../respond'

/** A seminary the person may work in (the Choose Seminary cards and the seminary switcher). */
export interface SeminaryChoice {
  id: number
  name: string
  type: SeminaryType
  city: string
  state: string
  owner: string
}

/** The answer of a sign-in: the session, and the seminaries to choose from when the person is linked to more than one. */
export interface SignInAnswer {
  token: string
  user: SessionUser
  menu: MenuEntry[]
  seminaries: SeminaryChoice[]
  /** True when the person must pick a seminary before entering (linked to two or more). */
  needsChoice: boolean
}

/** A person the prototype's "View As" switch can become. */
export interface PrototypeAccount {
  key: string
  name: string
  roleLabel: string
  email: string
}

const TOKEN = 'prototype-session'

const choicesOf = (account: Account): SeminaryChoice[] =>
  db.seminaries.filter((seminary) => account.seminaryIds.includes(seminary.id))
    .map((seminary) => ({ id: seminary.id, name: seminary.name, type: seminary.type, city: seminary.city, state: seminary.state, owner: seminary.owner }))

/** The session of `account`: entered straight into its only seminary, or waiting for a choice (in `seminaryId` when one is asked for). */
function sessionOf(account: Account, seminaryId?: number): SignInAnswer {
  const seminaries = choicesOf(account)
  const chosen = seminaries.find((seminary) => seminary.id === seminaryId) ?? (seminaries.length === 1 ? seminaries[0] : undefined)
  const seminary = db.seminaries.find((item) => item.id === chosen?.id)
  return { token: TOKEN, user: sessionUserOf(account, seminary), menu: seminary ? menuOf(account) : [], seminaries, needsChoice: !seminary }
}

const currentAccount = (): Account | undefined => signInAccounts(TODAY).find((account) => account.key === useSession.getState().user?.id)

export const authApi = {
  /** Any password signs a known e-mail in (prototype); an unknown e-mail is refused with the sign-in message. */
  signIn: (email: string, password: string) => {
    const account = signInAccounts(TODAY).find((item) => item.email.toLowerCase() === email.trim().toLowerCase())
    if (!account || password.trim() === '') return refuse(401, 'Email Or Password Is Incorrect.')
    return ok(sessionOf(account), 'Signed In Successfully.')
  },

  /** Enters (or switches to) one of the person's seminaries. */
  chooseSeminary: (seminaryId: number) => {
    const account = currentAccount()
    if (!account?.seminaryIds.includes(seminaryId)) return refuse(403, 'You Are Not Linked To This Seminary.')
    return ok(sessionOf(account, seminaryId), 'Seminary Changed Successfully.')
  },

  /** The seminaries of the signed-in person (the switcher shows only when there are two or more). */
  mySeminaries: () => {
    const account = currentAccount()
    return ok(account ? choicesOf(account) : [])
  },

  /** Prototype only: every account the reviewer can view the portal as. */
  prototypeAccounts: () => ok(signInAccounts(TODAY).map((account): PrototypeAccount => ({ key: account.key, name: account.name, roleLabel: account.roleLabel, email: account.email }))),

  /** Prototype only: becomes another account without signing out; the menu and rights are rebuilt (a new sign-in). */
  viewAs: (key: string) => {
    const account = signInAccounts(TODAY).find((item) => item.key === key)
    if (!account) return refuse(404, 'No Record Found.')
    const current = useSession.getState().user?.dioceseId
    return ok(sessionOf(account, current && account.seminaryIds.includes(current) ? current : account.seminaryIds[0]), 'Signed In Successfully.')
  },

  forgotPassword: () => ok(null, 'A Password Reset Link Was Sent To Your Email.'),
}
