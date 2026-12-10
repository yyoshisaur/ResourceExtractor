using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ResourceExtractor;

public class ModelObject : IDictionary<string, object> {
	private readonly IDictionary<string, object> map = new Dictionary<string, object>();
	// Match the legacy XML order by recording both typed and dictionary fields as they are added.
	private readonly Dictionary<string, byte> attributeOrder = new();

	public ModelObject(int id) {
		Id = id;
	}

	[FieldInfo("id")]
	public int Id {
		get;
		set {
			field = value;
			attributeOrder.TryAdd("id", 0);
		}
	}
	[FieldInfo("en")]
	public string English {
		get;
		set => field = SetName("en", value);
	}
	[FieldInfo("ja")]
	public string Japanese {
		get;
		set => field = SetName("ja", value);
	}
	[FieldInfo("enl")]
	public string EnglishLog {
		get;
		set => field = SetName("enl", value);
	}
	[FieldInfo("jal")]
	public string JapaneseLog {
		get;
		set => field = SetName("jal", value);
	}

	private string SetName(string key, string value) {
		if (value is null) {
			attributeOrder.Remove(key);
		} else {
			attributeOrder.TryAdd(key, 0);
		}

		return value;
	}

	public object this[string key] {
		get {
			var field = FindField(key);
			return field is null ? map[key] : field.Value.Property.GetValue(this);
		}
		set {
			var field = FindField(key);
			if (field is not null) {
				field.Value.Property.SetValue(this, value);
			} else {
				map[key] = value;
				attributeOrder.TryAdd(key, 0);
			}
		}
	}

	public void Add(string key, object value) =>
		this[key] = value;

	public void Remove(string key) {
		if (map.Remove(key)) {
			attributeOrder.Remove(key);
		}
	}

	internal IEnumerable<KeyValuePair<string, object>> GetAttributes() {
		foreach (var key in attributeOrder.Keys) {
			yield return new(key, this[key]);
		}
	}

	public void Merge(ModelObject other) {
		foreach (var pair in other.GetAttributes()) {
			this[pair.Key] = pair.Value;
		}
	}

	public bool ContainsKey(string key) =>
		map.ContainsKey(key);

	public bool TryGetValue(string key, out object result) =>
		map.TryGetValue(key, out result);

	public static readonly Field[] Fields = [.. typeof(ModelObject).GetProperties()
		.Select(property => new Field(property, property.GetCustomAttribute<FieldInfoAttribute>()))
		.Where(field => field.Info is not null)
		.Select(field => field.Info.Name is not null ? field : field with { Info = new(MakeFieldName(field.Property.Name))})];

	private static Field? FindField(string key) {
		foreach (var field in Fields) {
			if (field.Info.Name == key) {
				return field;
			}
		}

		return null;
	}

	public readonly record struct Field(PropertyInfo Property, FieldInfoAttribute Info);

	private static string MakeFieldName(string input) =>
		new([.. input.SelectMany(c => Char.IsUpper(c) ? new[] { '_', Char.ToLowerInvariant(c) } : [c]).Skip(1)]);

	IEnumerator<KeyValuePair<string, object>> IEnumerable<KeyValuePair<string, object>>.GetEnumerator() =>
		map.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() =>
		map.GetEnumerator();

	public ICollection<string> Keys => map.Keys;
	public int Count => map.Count;
	public void CopyTo(KeyValuePair<string, object>[] array, int arrayIndex) =>
		map.CopyTo(array, arrayIndex);

	public ICollection<object> Values => throw new NotSupportedException();
	public bool IsReadOnly => throw new NotSupportedException();
	public void Add(KeyValuePair<string, object> item) => throw new NotSupportedException();
	bool IDictionary<string, object>.Remove(string key) => throw new NotSupportedException();
	public void Clear() => throw new NotSupportedException();
	public bool Contains(KeyValuePair<string, object> item) => throw new NotSupportedException();
	bool ICollection<KeyValuePair<string, object>>.Remove(KeyValuePair<string, object> item) => throw new NotSupportedException();
}
