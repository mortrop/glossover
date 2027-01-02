---
title: Online translation
description: Translate the screen with OpenAI, Gemini, OpenRouter or a local model in Ollama. It is optional and uses your own key.
head:
  - tag: title
    content: Translate the screen with OpenAI, Gemini or Ollama | Glossover
---

The models that come with Glossover are fast and work offline, but they do not
understand jokes, characters or the scene. A language model does it better. It is off
until you turn it on in **Online translation** in the tray panel.

1. Choose a service and paste your **API key**. **Get a key** opens the right page.
2. Turn on **Translate online**. The app translates a short sentence and says whether it
   works.

The text found on the screen is then sent to the service, also in apps in which live
translation starts by itself. Pictures are never sent. Read how the service treats the texts:
Google, for example, may use those from its free plan to improve its products.

![The window with the service, the key and the tokens used](../../../../../assets/online.png)

## Services

| Service | What you need |
|---|---|
| OpenAI, Google Gemini | A key. A cheap and fast model is already chosen. |
| OpenRouter | A key and the name of a model from its list |
| Ollama | The name of a model that you have downloaded. No key, and nothing leaves your computer. |
| Other | The address of a service or program that understands the format of OpenAI, such as LM Studio |

An address has to start with `https`. Only programs on this computer can use `http`.

## Explain an idiom or a joke

While online translation is on, there is a question mark next to
[the meaning of a word](/glossover/guide/translate/#see-what-a-word-means). Press it, and the model
explains in your language what the chosen words mean in this text. Drag over a whole idiom to ask about
all of it. If you have not chosen any word, it explains the whole text.

Only this text is sent, and only when you press the button. A model can be wrong, above all a small
one.

## Cost

The service charges your account. The window shows how many tokens you have used this
month, counted from the answers of the service. A token is a part of a word, and both the
text and the translation count. In live translation the last few lines are sent again
with every new one, so that the model knows who is speaking. After the **monthly limit** the models on
this computer translate until the end of the month. Set a limit on the side of the service
too, because Glossover does not see what other programs use.

## When the service does not work

The translation goes on with the offline models, and the panel says why, for example
**Offline: wrong key**. The service is tried again after half a minute.

One subtitle usually takes longer than offline, from a fraction of a second to a few
seconds. For fast dialogues the offline models can be the better choice.
