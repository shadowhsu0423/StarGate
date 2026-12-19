"use strict";

const assert = require("assert");
const fs = require("fs");
const path = require("path");

const REQUIRED_LOCALES = ["zh-TW", "en"];
const REQUIRED_DEVICES = ["keyboardMouse", "gamepad"];
const FORBIDDEN_KEY_FIELDS = ["key", "keycode", "keyCode", "button", "hotkey", "binding"];
const NAMESPACE_KEY_PATTERN = /^[a-z0-9]+(\.[a-z0-9_]+)+$/;

function validateGatherData(data) {
  assert.strictEqual(typeof data, "object", "data must be an object");
  assert.notStrictEqual(data, null, "data must not be null");
  assert.strictEqual(data.schemaVersion, 1, "schemaVersion must be 1");
  assert.ok(Array.isArray(data.prompts) && data.prompts.length > 0, "prompts must be a non-empty array");
  assert.strictEqual(typeof data.locales, "object", "locales must be an object");
  assert.notStrictEqual(data.locales, null, "locales must not be null");

  const localeKeySets = {};
  for (const locale of REQUIRED_LOCALES) {
    const table = data.locales[locale];
    assert.strictEqual(typeof table, "object", `missing locale table: ${locale}`);
    assert.notStrictEqual(table, null, `locale table must not be null: ${locale}`);

    const keys = Object.keys(table).sort();
    assert.ok(keys.length > 0, `locale table must not be empty: ${locale}`);
    for (const key of keys) {
      assert.ok(NAMESPACE_KEY_PATTERN.test(key), `invalid locale key format: ${key}`);
      const value = table[key];
      assert.strictEqual(typeof value, "string", `locale value must be string: ${locale}.${key}`);
      assert.ok(value.trim().length > 0, `locale value must not be empty: ${locale}.${key}`);
    }
    localeKeySets[locale] = keys;
  }

  const baseKeys = localeKeySets[REQUIRED_LOCALES[0]];
  for (let i = 1; i < REQUIRED_LOCALES.length; i += 1) {
    const locale = REQUIRED_LOCALES[i];
    assert.deepStrictEqual(
      localeKeySets[locale],
      baseKeys,
      `locale keys mismatch between ${REQUIRED_LOCALES[0]} and ${locale}`
    );
  }

  const validLocaleKeys = new Set(baseKeys);
  for (const prompt of data.prompts) {
    assert.ok(NAMESPACE_KEY_PATTERN.test(prompt.id), `invalid prompt id: ${prompt.id}`);
    assert.ok(NAMESPACE_KEY_PATTERN.test(prompt.actionId), `invalid actionId: ${prompt.actionId}`);
    assert.ok(validLocaleKeys.has(prompt.labelKey), `missing labelKey in locales: ${prompt.labelKey}`);

    for (const forbidden of FORBIDDEN_KEY_FIELDS) {
      assert.strictEqual(
        Object.prototype.hasOwnProperty.call(prompt, forbidden),
        false,
        `prompt must not contain hardcoded key field: ${forbidden}`
      );
    }

    assert.strictEqual(typeof prompt.devices, "object", `missing devices for ${prompt.id}`);
    assert.notStrictEqual(prompt.devices, null, `devices must not be null for ${prompt.id}`);
    for (const device of REQUIRED_DEVICES) {
      const deviceConfig = prompt.devices[device];
      assert.strictEqual(typeof deviceConfig, "object", `missing device ${device} for ${prompt.id}`);
      assert.notStrictEqual(deviceConfig, null, `device ${device} must not be null for ${prompt.id}`);
      assert.strictEqual(deviceConfig.bindingState, "unbound", `bindingState must be unbound for ${prompt.id}.${device}`);
      assert.ok(validLocaleKeys.has(deviceConfig.hintKey), `missing hintKey in locales: ${deviceConfig.hintKey}`);

      for (const forbidden of FORBIDDEN_KEY_FIELDS) {
        assert.strictEqual(
          Object.prototype.hasOwnProperty.call(deviceConfig, forbidden),
          false,
          `device config must not contain hardcoded key field: ${forbidden}`
        );
      }
    }
  }
}

function loadGatherData() {
  const filePath = path.resolve(__dirname, "..", "..", "content", "ui", "gather.json");
  const raw = fs.readFileSync(filePath, "utf8");
  return JSON.parse(raw);
}

function runTests() {
  const data = loadGatherData();
  validateGatherData(data);

  // 負向測例 1：語系缺鍵必須失敗
  const missingKeyData = JSON.parse(JSON.stringify(data));
  delete missingKeyData.locales.en["ui.gather.action.interact"];
  assert.throws(() => validateGatherData(missingKeyData), /mismatch|missing/i);

  // 負向測例 2：語系空值必須失敗
  const emptyValueData = JSON.parse(JSON.stringify(data));
  emptyValueData.locales["zh-TW"]["ui.gather.action.cancel"] = "   ";
  assert.throws(() => validateGatherData(emptyValueData), /must not be empty/i);

  // 負向測例 3：硬編碼按鍵欄位必須失敗
  const hardcodedKeyData = JSON.parse(JSON.stringify(data));
  hardcodedKeyData.prompts[0].devices.keyboardMouse.key = "E";
  assert.throws(() => validateGatherData(hardcodedKeyData), /hardcoded key field/i);

  console.log("PASS: tests/ui/gather.cjs");
}

if (require.main === module) {
  runTests();
}

module.exports = {
  validateGatherData
};
